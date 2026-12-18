using ArpgBase.Rifts;

namespace ArpgBase.World;

public sealed record ZoneVisit(
    int Seed, DifficultyDefinition Difficulty, bool HasHostMonsters = false, RiftTicket? Rift = null)
{
    public bool ShouldPopulate(ZoneDefinition definition) => !HasHostMonsters || definition.Kind != ZoneKind.Hunt;
}
