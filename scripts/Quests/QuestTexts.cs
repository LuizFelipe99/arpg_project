using ArpgBase.Core;

namespace ArpgBase.Quests;

public static class QuestTexts
{
    public static string DescribeGoal(QuestDefinition quest, GameCatalog catalog)
    {
        return quest.Kind switch
        {
            QuestKind.KillInZone => $"Monstros derrotados: {catalog.GetZone(quest.TargetId!).Name}",
            QuestKind.KillElites => "Elites derrotados no ato",
            QuestKind.ReachZone => $"Chegar ao waypoint: {catalog.GetZone(quest.TargetId!).Name}",
            QuestKind.CompleteAct => "Derrotar o chefe do ato",
            QuestKind.ClearDifficulty => $"Vencer a dificuldade {catalog.GetDifficultyOrDefault(quest.TargetId).Name}",
            QuestKind.ReachRiftLevel => "Maior Fenda vencida",
            _ => string.Empty
        };
    }

    public static string DescribeReward(QuestReward reward, GameCatalog catalog)
    {
        var text = $"{reward.Experience:N0} de XP  •  {reward.Gold:N0} de ouro";
        return reward.EssenceId is { } essenceId
            ? $"{text}  •  {catalog.GetEssence(essenceId).Name} ×{reward.EssenceAmount}"
            : text;
    }
}
