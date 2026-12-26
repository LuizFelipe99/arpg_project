namespace ArpgBase.Bestiary;

public sealed record BestiaryGoals(int Resistances, int Mastery);

public sealed record BestiaryEntry(string EnemyId, string Page, string Lore, bool IsBoss);

public sealed record BestiaryRules(
    BestiaryGoals CommonKills, BestiaryGoals BossKills, IReadOnlyList<BestiaryEntry> Entries)
{
    public BestiaryGoals GetGoals(BestiaryEntry entry) => entry.IsBoss ? BossKills : CommonKills;
}
