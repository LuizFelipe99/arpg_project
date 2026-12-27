namespace ArpgBase.Items;

public sealed class EquippedSets(IEnumerable<ItemDefinition> equippedDefinitions)
{
    private readonly List<IGrouping<string, BuildDefinition>> _sets = equippedDefinitions
        .Select(definition => definition.Build)
        .OfType<BuildDefinition>()
        .GroupBy(build => build.Id)
        .ToList();

    public int CountPieces(BuildDefinition build) => _sets.Find(pieces => pieces.Key == build.Id)?.Count() ?? 0;

    public IEnumerable<StatRoll> ListStats() => ListActiveTiers().SelectMany(tier => tier.Stats);

    public IEnumerable<UniqueEffect> ListSkillEffects() => ListActiveTiers().SelectMany(tier => tier.SkillEffects);

    private IEnumerable<SetTier> ListActiveTiers()
    {
        return _sets.SelectMany(pieces => pieces.First().Tiers.Where(tier => tier.Pieces <= pieces.Count()));
    }
}
