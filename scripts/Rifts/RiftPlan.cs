using ArpgBase.World;

namespace ArpgBase.Rifts;

public sealed record RiftPlan(
    RiftTicket Ticket,
    int Seed,
    ZoneDefinition Map,
    ZoneDefinition Arena,
    DifficultyDefinition Difficulty,
    IReadOnlyList<RiftModifierDefinition> Modifiers,
    int MechanicCount,
    float TimeLimitSeconds,
    float DeathPenaltySeconds)
{
    public int Level => Ticket.Level;

    public float PlayerHealingMultiplier =>
        Modifiers.Aggregate(1f, (multiplier, modifier) => multiplier * modifier.PlayerHealingMultiplier);

    public ZoneVisit CreateVisit(bool hasHostMonsters = false) => new(Seed, Difficulty, hasHostMonsters, Ticket);

    public ZoneDefinition? Resolve(string zoneId)
    {
        return zoneId switch
        {
            RiftZones.MapId => Map,
            RiftZones.ArenaId => Arena,
            _ => null
        };
    }
}
