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

    public void Begin(string bossId, RiftFightMode mode)
    {
        if (player.IsTraveling || FindRequestedBoss(bossId, mode) is not { } boss || FindBlockReason(boss, mode) is not null)
        {
            return;
        }

        var ticket = new RiftTicket(boss.UnlockRiftLevel, CurrentZone.Act, mode);
        if (planner.PlanBossFight(ticket, random.Next()) is not { } fight || !groupTravel.CanEnterOnOwn(fight.Arena))
        {
            return;
        }

        if (mode == RiftFightMode.Torment && !player.Character.TormentKeys.TryRemove(TormentRules.FindKeyId(boss.Id), 1))
        {
            return;
        }

        travel(() => navigator.Enter(fight.Arena, false, fight.CreateVisit()));
    }

    public string? FindBlockReason(RiftBossDefinition boss, RiftFightMode mode)
    {
        return mode switch
        {
            RiftFightMode.Torment when !World.HasDefeated(boss) => Localize("Derrote o chefe na Fenda antes do Tormento."),
            RiftFightMode.Torment when player.Character.TormentKeys.Count(TormentRules.FindKeyId(boss.Id)) == 0 =>
                Localize($"Precisa de uma Chave do Tormento deste chefe. Elas caem nas Fendas nível {catalog.Torment.MinimumRiftLevel} ou mais."),
            RiftFightMode.Final when !World.HasAllTormentSeals => Localize("Vença os quatro chefes no Tormento para juntar os quatro Selos."),
            RiftFightMode.Normal when !World.HasUnlocked(boss) => Localize($"Vença a Fenda nível {boss.UnlockRiftLevel}."),
            _ => null
        };
    }

    private RiftBossDefinition? FindRequestedBoss(string bossId, RiftFightMode mode)
    {
        return mode == RiftFightMode.Final ? catalog.Torment.FinalBoss : catalog.FindRiftBoss(bossId);
    }

    public string? Complete(Boss boss)
    {
        if (!RiftZones.IsBossArena(CurrentZone) || FindCurrentFight() is not { } fight)
        {
            return null;
        }

        lootSpawner.DropRiftBossReward(boss.GlobalPosition + RewardOffset);
        BossDefeated?.Invoke(fight.Boss, (Time.GetTicksMsec() - _arrivalMilliseconds) / 1000f);
        return fight.Ticket.IsTormented ? DescribeTormentVictory(fight.Boss) : DescribeVictory(fight.Boss);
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
        var subtitle = fight.Ticket.Mode switch
        {
            RiftFightMode.Torment => Localize("Tormento"),
            RiftFightMode.Final => Localize("Chefe final das Fendas"),
            _ => Localize($"Chefe da Fenda nível {fight.Boss.UnlockRiftLevel}")
        };
        hud.Announce($"{name}\n{subtitle}", Color.FromHtml(fight.Boss.ColorHex));
    }

    private string DescribeTormentVictory(RiftBossDefinition boss)
    {
        var isFirstVictory = World.RecordTormentVictory(boss);
        if (boss.IsFinal)
        {
            return isFirstVictory ? Localize("O Coração da Fenda caiu!\nVocê venceu o topo das Fendas") : Localize("Chefe final vencido de novo");
        }

        if (!isFirstVictory)
        {
            return Localize("Chefe do Tormento vencido de novo");
        }

        return World.HasAllTormentSeals
            ? Localize("Quarto Selo do Tormento!\nO chefe final está aberto na aba Chefes")
            : Localize($"Selo do Tormento {World.TormentSealCount} de {catalog.RiftBosses.Count}");
    }

    private string DescribeVictory(RiftBossDefinition boss)
    {
        if (!World.HasUnlocked(boss))
        {
            return Localize($"Vença a Fenda nível {boss.UnlockRiftLevel} para esta vitória contar no seu progresso");
        }

        if (!World.RecordRiftBossVictory(boss))
        {
            return Localize("Chefe da Fenda vencido de novo");
        }

        return World.HighestOpenableRiftLevel > boss.UnlockRiftLevel
            ? Localize($"Fenda nível {boss.UnlockRiftLevel + 1} liberada")
            : Localize("Chefe da Fenda vencido pela primeira vez");
    }
}
