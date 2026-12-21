using ArpgBase.World;

namespace ArpgBase.Rifts;

public sealed record RiftBossFight(
    RiftTicket Ticket,
    int Seed,
    RiftBossDefinition Boss,
    ZoneDefinition Arena,
    DifficultyDefinition Difficulty)
{
    public ZoneVisit CreateVisit(bool hasHostMonsters = false) => new(Seed, Difficulty, hasHostMonsters, Ticket);
}
