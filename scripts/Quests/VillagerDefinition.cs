namespace ArpgBase.Quests;

public sealed record VillagerDefinition(
    string Name,
    string ChapterId,
    int Column,
    int Row,
    string Greeting,
    string Farewell,
    string TexturePath,
    IReadOnlyList<string> Parts,
    IReadOnlyDictionary<string, string> Colors);

public sealed record VillagerRules(
    IReadOnlyDictionary<string, string> Colors,
    IReadOnlyList<VillagerDefinition> Villagers);
