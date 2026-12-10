namespace ArpgBase.Items;

public sealed record StatRoll(StatType Stat, float Value);

public sealed record ItemInstance(
    Guid Id,
    string DefinitionId,
    string RarityId,
    int ItemLevel,
    IReadOnlyList<StatRoll> Stats);
