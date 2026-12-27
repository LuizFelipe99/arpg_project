namespace ArpgBase.Quests;

public enum QuestKind
{
    KillInZone,
    KillElites,
    ReachZone,
    CompleteAct,
    ClearDifficulty,
    ReachRiftLevel
}

public sealed record QuestEquipment(string RarityId, int ItemLevel);

public sealed record QuestReward(
    float Experience,
    long Gold,
    string? EssenceId = null,
    int EssenceAmount = 0,
    QuestEquipment? Equipment = null);

public sealed record QuestDefinition(
    string Id,
    string Giver,
    string Title,
    string Description,
    string Completion,
    QuestKind Kind,
    int Amount,
    QuestReward Reward,
    string? TargetId = null);

public sealed record QuestChapter(
    string Id,
    int Act,
    string Title,
    string Story,
    IReadOnlyList<QuestDefinition> Quests,
    string? RequiredDifficultyId = null)
{
    public string Name => Act > 0 ? Localize($"Ato {Act}") : Localize("Epílogo");
}

public sealed record BossLines(string Awakening, string Defeat);

public sealed record QuestRules(
    IReadOnlyList<string> Prologue,
    IReadOnlyList<QuestChapter> Chapters,
    IReadOnlyDictionary<string, string> ZoneLines,
    IReadOnlyDictionary<string, BossLines> BossLines)
{
    public QuestDefinition? FindQuest(string questId)
    {
        return Chapters.SelectMany(chapter => chapter.Quests).FirstOrDefault(quest => quest.Id == questId);
    }
}
