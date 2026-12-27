namespace ArpgBase.Items;

public sealed record SetTier(
    int Pieces,
    IReadOnlyList<StatRoll> Stats,
    IReadOnlyList<UniqueEffect> SkillEffects,
    string Description);
