namespace ArpgBase.World;

public sealed record ZoneVisit(int Seed, DifficultyDefinition Difficulty, bool HasHostMonsters = false)
{
    public bool ShouldPopulate(ZoneDefinition definition) => !HasHostMonsters || definition.Kind != ZoneKind.Hunt;
}
