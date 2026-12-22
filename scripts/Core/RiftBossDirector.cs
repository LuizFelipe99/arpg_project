using ArpgBase.Enemies;
using ArpgBase.Interface;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Rifts;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class RiftBossDirector(
    GameCatalog catalog,
    RiftPlanner planner,
    ZoneNavigator navigator,
    Player player,
    LootSpawner lootSpawner,
    GroupTravel groupTravel,
    Hud hud,
    Action<Action> travel,
    Random random)
{
    private static readonly Vector2 RewardOffset = new(0f, 110f);

    private ulong _arrivalMilliseconds;

    public event Action<RiftBossDefinition, float>? BossDefeated;

    private ZoneDefinition CurrentZone => navigator.CurrentZone.Definition;
    private WorldProgress World => player.Character.World;

    public void Initialize()
    {
        navigator.ZoneEntered += AnnounceArrival;
    }

    public void Begin(string bossId)
    {
        if (catalog.FindRiftBoss(bossId) is not { } boss || !World.HasUnlocked(boss))
        {
            return;
        }

        var ticket = new RiftTicket(boss.UnlockRiftLevel, CurrentZone.Act);
        if (planner.PlanBossFight(ticket, random.Next()) is not { } fight || !groupTravel.CanEnterOnOwn(fight.Arena))
        {
            return;
        }

        travel(() => navigator.Enter(fight.Arena, false, fight.CreateVisit()));
    }

    public string? Complete(Boss boss)
    {
        if (!RiftZones.IsBossArena(CurrentZone) || FindCurrentFight() is not { } fight)
        {
            return null;
        }

        DropReward(fight, boss.GlobalPosition + RewardOffset);
        BossDefeated?.Invoke(fight.Boss, (Time.GetTicksMsec() - _arrivalMilliseconds) / 1000f);
        return DescribeVictory(fight.Boss);
    }

    private RiftBossFight? FindCurrentFight()
    {
        var visit = navigator.CurrentVisit;
        return visit.Rift is { } ticket ? planner.PlanBossFight(ticket, visit.Seed) : null;
    }

    private void AnnounceArrival(Zone zone)
    {
        if (!RiftZones.IsBossArena(zone.Definition) || FindCurrentFight() is not { } fight)
        {
            return;
        }

        _arrivalMilliseconds = Time.GetTicksMsec();
        var name = catalog.GetEnemy(fight.Boss.EnemyId).Name;
        hud.Announce($"{name}\nChefe da Fenda nível {fight.Boss.UnlockRiftLevel}", Color.FromHtml(fight.Boss.ColorHex));
    }

    private void DropReward(RiftBossFight fight, Vector2 position)
    {
        var reward = fight.Boss.Reward;
        var treasure = new TreasureDrop(
            fight.Difficulty.GetLevel(fight.Arena),
            fight.Difficulty,
            reward.ItemCount,
            reward.Quality,
            reward.GoldMultiplier,
            reward.EssenceRolls);
        lootSpawner.DropTreasure(position, treasure);
        lootSpawner.DropRiftBossEssences(position);
    }

    private string DescribeVictory(RiftBossDefinition boss)
    {
        if (!World.HasUnlocked(boss))
        {
            return $"Vença a Fenda nível {boss.UnlockRiftLevel} para esta vitória contar no seu progresso";
        }

        if (!World.RecordRiftBossVictory(boss))
        {
            return "Chefe da Fenda vencido de novo";
        }

        return World.HighestOpenableRiftLevel > boss.UnlockRiftLevel
            ? $"Fenda nível {boss.UnlockRiftLevel + 1} liberada"
            : "Chefe da Fenda vencido pela primeira vez";
    }
}
