using ArpgBase.Enemies;
using ArpgBase.Interface;
using ArpgBase.Items;
using ArpgBase.Online;
using ArpgBase.Players;
using ArpgBase.Rifts;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class RiftDirector(
    GameCatalog catalog,
    RiftPlanner planner,
    ZoneNavigator navigator,
    EnemyHorde horde,
    Player player,
    LootSpawner lootSpawner,
    MapMechanicDirector mapMechanics,
    GameRoom room,
    GroupTravel groupTravel,
    Hud hud,
    Action<Action> travel,
    Random random)
{
    private const float SnapshotIntervalSeconds = 0.5f;
    private const int PortalSearchRadius = 5;

    private static readonly Vector2I GuardianPortalCellOffset = new(0, -3);
    private static readonly Vector2 CompletionRewardOffset = new(0f, 110f);
    private static readonly Color DangerColor = new(1f, 0.45f, 0.4f);

    private RiftRun? _run;
    private Portal? _guardianPortal;
    private float _snapshotCountdown;

    public event Action<int, int>? RiftCompleted;

    private RiftRules Rules => catalog.Rifts;
    private Color RiftColor => Color.FromHtml(Rules.ColorHex);
    private ZoneDefinition CurrentZone => navigator.CurrentZone.Definition;
    private bool IsInRift => _run is not null && RiftZones.IsRift(CurrentZone);
    private bool IsAuthority => !room.IsGuest;

    public void Initialize()
    {
        navigator.ZoneBuilt += PrepareZone;
        navigator.ZoneEntered += HandleZoneEntered;
        room.Rifts.SnapshotReceived += snapshot => _run?.Synchronize(snapshot);
        room.Rifts.DeathReported += PenalizeRemoteDeath;
    }

    public float FindUniqueChanceBonus(ZoneDefinition zone)
    {
        return RiftZones.IsRift(zone) ? Rules.UniqueChanceBonus : 0f;
    }

    public void PlaceEntrance(Zone town)
    {
        if (!player.Character.World.HasUnlockedRifts || town.Layout.RiftCell is not { } riftCell)
        {
            return;
        }

        var entrance = town.OpenRiftPortal(ZoneLayout.ToPosition(riftCell), RiftColor);
        entrance.SetPrompt("[F] Fendas");
        entrance.Interacted += hud.OpenRiftPanel;
        entrance.PlayerLeft += hud.CloseRiftPanel;
    }

    public void Begin(int level)
    {
        if (!player.Character.World.CanOpenRift(level))
        {
            return;
        }

        var plan = planner.Plan(new RiftTicket(level, CurrentZone.Act), random.Next());
        if (!groupTravel.CanEnterOnOwn(plan.Map))
        {
            return;
        }

        travel(() => navigator.Enter(plan.Map, false, plan.CreateVisit()));
    }

    public void Tick(float elapsedSeconds)
    {
        if (_run is null)
        {
            return;
        }

        _run.Tick(elapsedSeconds);
        BroadcastPeriodically(elapsedSeconds);
    }

    public void HandleEnemyDeath(Enemy enemy)
    {
        if (_run is null || !IsAuthority || enemy is Boss || !RiftZones.IsMap(CurrentZone))
        {
            return;
        }

        _run.AddProgress(CountProgress(enemy));
    }

    public string? Complete(Boss boss)
    {
        if (_run is null || !RiftZones.IsArena(CurrentZone) || _run.IsCompleted)
        {
            return null;
        }

        _run.Complete();
        RiftCompleted?.Invoke(_run.Plan.Level, _run.DeathCount);
        DropCompletionReward(boss.GlobalPosition + CompletionRewardOffset);
        return DescribeCompletion(_run) + DescribeTormentKey(GrantTormentKey(_run.Plan.Level));
    }

    private RiftBossDefinition? GrantTormentKey(int riftLevel)
    {
        var torment = catalog.Torment;
        if (riftLevel < torment.MinimumRiftLevel || catalog.RiftBosses.Count == 0 || random.NextSingle() >= torment.KeyDropChance)
        {
            return null;
        }

        var boss = catalog.RiftBosses[random.Next(catalog.RiftBosses.Count)];
        return player.Character.TormentKeys.TryAdd(TormentRules.FindKeyId(boss.Id), 1) ? boss : null;
    }

    private string DescribeTormentKey(RiftBossDefinition? boss)
    {
        return boss is null ? string.Empty : $"\nChave do Tormento: {catalog.GetEnemy(boss.EnemyId).Name.Split(',')[0]}";
    }

    public bool HandleDeath()
    {
        if (!IsInRift)
        {
            return false;
        }

        if (_run!.IsCompleted)
        {
            hud.Announce("Você morreu", DangerColor);
            return true;
        }

        if (room.IsGuest)
        {
            room.Rifts.ReportDeath(_run.Plan.Seed);
        }

        _run.ApplyDeathPenalty();
        hud.Announce($"Você morreu\n+{Rules.DeathPenaltySeconds:0} s no tempo da Fenda", DangerColor);
        return true;
    }

    public void Respawn()
    {
        if (!IsInRift)
        {
            return;
        }

        var entryPosition = ZoneLayout.ToPosition(navigator.CurrentZone.Layout.EntryCell);
        travel(() => player.ArriveAt(entryPosition));
    }

    public bool TryLeave()
    {
        if (!IsInRift)
        {
            return false;
        }

        if (_run!.IsCompleted)
        {
            LeaveToTown();
            return true;
        }

        hud.ConfirmRiftLeave(LeaveToTown);
        return true;
    }

    private void PrepareZone(Zone zone)
    {
        if (!RiftZones.IsMap(zone.Definition))
        {
            return;
        }

        zone.RemoveWaypoint();
        var visit = navigator.CurrentVisit;
        if (!visit.ShouldPopulate(zone.Definition) || visit.Rift is not { } ticket)
        {
            return;
        }

        PlaceMechanics(zone, planner.Plan(ticket, visit.Seed));
    }

    private void PlaceMechanics(Zone zone, RiftPlan plan)
    {
        var unlockedIds = player.Character.World.UnlockedMechanicIds;
        var unlockedMechanics = catalog.MapMechanics.Mechanics
            .Where(mechanic => unlockedIds.Contains(mechanic.Id))
            .OrderBy(_ => random.Next())
            .ToList();
        var plannedMechanics = unlockedMechanics.Take(plan.MechanicCount).ToList();
        foreach (var mechanic in plannedMechanics)
        {
            mapMechanics.Place(zone, mechanic, plan.Difficulty);
        }

        mapMechanics.PlaceBonusMechanics(zone, unlockedMechanics.Except(plannedMechanics), plan.Difficulty);
    }

    private void HandleZoneEntered(Zone zone)
    {
        _guardianPortal = null;
        var visit = navigator.CurrentVisit;
        if (!RiftZones.IsRift(zone.Definition) || visit.Rift is not { } ticket)
        {
            EndRun();
            return;
        }

        if (_run?.Plan.Seed != visit.Seed)
        {
            StartRun(planner.Plan(ticket, visit.Seed), zone);
        }

        player.Vitals.HealingMultiplier = _run!.Plan.PlayerHealingMultiplier;
        hud.TrackRift(_run);
        hud.Announce(DescribeEntrance(zone, _run.Plan), RiftColor);
        if (RiftZones.IsMap(zone.Definition) && _run.Phase == RiftPhase.GuardianAwake)
        {
            OpenGuardianPortal();
        }
    }

    private void StartRun(RiftPlan plan, Zone zone)
    {
        _run = new RiftRun(plan);
        _run.GuardianAwakened += HandleGuardianAwakened;
        _run.TimeRanOut += () => hud.Announce(
            "Tempo esgotado\nVencer o guardião ainda dá recompensa, mas não libera o próximo nível", DangerColor);
        _snapshotCountdown = 0f;
        if (!IsAuthority || !RiftZones.IsMap(zone.Definition))
        {
            return;
        }

        _run.Require(CountRequiredProgress(), Rules.NormalProgress, Rules.EliteProgress);
    }

    private void EndRun()
    {
        if (_run is null)
        {
            return;
        }

        _run = null;
        player.Vitals.HealingMultiplier = 1f;
        hud.TrackRift(null);
    }

    private int CountRequiredProgress()
    {
        var totalProgress = horde.Enemies
            .Where(enemy => enemy is not Boss && enemy is not TrainingDummy && enemy.IsAlive)
            .Sum(CountProgress);
        return (int)MathF.Ceiling(totalProgress * Rules.ProgressRequiredRatio);
    }

    private int CountProgress(Enemy enemy)
    {
        return enemy.IsElite ? Rules.EliteProgress : Rules.NormalProgress;
    }

    private void HandleGuardianAwakened()
    {
        hud.Announce("O guardião da Fenda despertou!\nEntre no portal para enfrentá-lo", RiftColor);
        if (RiftZones.IsMap(CurrentZone))
        {
            OpenGuardianPortal();
        }

        _snapshotCountdown = 0f;
    }

    private void OpenGuardianPortal()
    {
        if (_guardianPortal is not null && GodotObject.IsInstanceValid(_guardianPortal))
        {
            return;
        }

        var zone = navigator.CurrentZone;
        _guardianPortal = zone.OpenRiftPortal(FindGuardianPortalPosition(zone.Layout), RiftColor);
        _guardianPortal.SetPrompt(room.IsGuest ? "Portal do guardião: o líder do grupo entra" : "[F] Enfrentar o guardião");
        _guardianPortal.Interacted += EnterArena;
    }

    private Vector2 FindGuardianPortalPosition(ZoneLayout layout)
    {
        var playerCell = ZoneLayout.ToCell(player.GlobalPosition);
        var targetCell = playerCell + GuardianPortalCellOffset;
        var portalCell = ZoneLayout.EnumerateCells(new Rect2I(targetCell, Vector2I.One).Grow(PortalSearchRadius))
            .Where(layout.IsWalkable)
            .Where(cell => cell != playerCell)
            .OrderBy(cell => cell.DistanceSquaredTo(targetCell))
            .Cast<Vector2I?>()
            .FirstOrDefault() ?? playerCell;
        return ZoneLayout.ToPosition(portalCell);
    }

    private void EnterArena()
    {
        if (_run is null || !groupTravel.CanEnterOnOwn(_run.Plan.Arena))
        {
            return;
        }

        var plan = _run.Plan;
        travel(() => navigator.Enter(plan.Arena, false, plan.CreateVisit()));
    }

    private void LeaveToTown()
    {
        var town = catalog.GetTownOfAct(CurrentZone.Act);
        travel(() => navigator.Enter(town, false));
    }

    private void PenalizeRemoteDeath(int seed)
    {
        if (_run?.Plan.Seed != seed)
        {
            return;
        }

        _run.ApplyDeathPenalty();
        _snapshotCountdown = 0f;
    }

    private void BroadcastPeriodically(float elapsedSeconds)
    {
        if (!room.IsHost || !IsInRift)
        {
            return;
        }

        _snapshotCountdown -= elapsedSeconds;
        if (_snapshotCountdown > 0f)
        {
            return;
        }

        _snapshotCountdown = SnapshotIntervalSeconds;
        room.Rifts.Broadcast(_run!.CreateSnapshot());
    }

    private void DropCompletionReward(Vector2 position)
    {
        var plan = _run!.Plan;
        var reward = Rules.CompletionReward;
        var itemCount = reward.ItemCount + (_run.WasCompletedInTime ? reward.BonusItemCountInTime : 0);
        var treasure = new TreasureDrop(
            plan.Difficulty.GetLevel(plan.Arena),
            plan.Difficulty,
            itemCount,
            reward.Quality,
            reward.GoldMultiplier,
            reward.EssenceRolls);
        lootSpawner.DropTreasure(position, treasure);
    }

    private string DescribeCompletion(RiftRun run)
    {
        var level = run.Plan.Level;
        var time = RiftTexts.FormatTime(run.ElapsedSeconds);
        if (!run.WasCompletedInTime)
        {
            return $"Fenda nível {level} vencida fora do tempo ({time})\nO próximo nível continua fechado";
        }

        return player.Character.World.RecordRiftVictory(level)
            ? $"Fenda nível {level} vencida em {time}!\nNível {level + 1} liberado"
            : $"Fenda nível {level} vencida em {time}";
    }

    private static string DescribeEntrance(Zone zone, RiftPlan plan)
    {
        if (RiftZones.IsArena(zone.Definition))
        {
            return $"Guardião da Fenda nível {plan.Level}\n{zone.Definition.Name}";
        }

        var rules = RiftTexts.DescribeModifiers(plan.Modifiers);
        return rules.Length == 0
            ? $"Fenda nível {plan.Level}\nEncha a barra com abates"
            : $"Fenda nível {plan.Level}\nRegras: {rules}";
    }
}
