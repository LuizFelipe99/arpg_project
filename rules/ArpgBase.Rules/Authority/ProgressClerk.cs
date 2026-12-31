using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Rifts;

namespace ArpgBase.Authority;

public sealed class ProgressClerk(GameCatalog catalog)
{
    private readonly RiftPlanner _riftPlanner = new(catalog);

    public CharacterSave Record(CharacterSave save, CollectLoot loot)
    {
        var character = new Character(save, catalog);
        foreach (var source in loot.Sources)
        {
            Record(character, source);
        }

        return save with
        {
            QuestProgress = new Dictionary<string, int>(character.Quests.Progress),
            HighestRiftLevel = character.World.HighestRiftLevel,
            DefeatedRiftBossIds = [.. character.World.DefeatedRiftBossIds],
            TormentVictoryIds = [.. character.World.TormentVictoryIds]
        };
    }

    private void Record(Character character, LootSource source)
    {
        switch (source)
        {
            case KillLoot kill when catalog.FindZone(kill.Place.ZoneId) is { } zone:
                character.Quests.RecordKill(zone, kill.IsElite);
                return;
            case RiftCompletionLoot { IsInTime: true, Place.Rift: { } ticket }:
                character.World.RecordRiftVictory(ticket.Level);
                return;
            case RiftBossLoot { Place.Rift: { } fight }:
                RecordRiftBoss(character.World, fight);
                return;
        }
    }

    private void RecordRiftBoss(WorldProgress world, RiftTicket fight)
    {
        if (_riftPlanner.FindFightBoss(fight) is not { } boss)
        {
            return;
        }

        if (fight.IsTormented)
        {
            world.RecordTormentVictory(boss);
            return;
        }

        world.RecordRiftBossVictory(boss);
    }
}
