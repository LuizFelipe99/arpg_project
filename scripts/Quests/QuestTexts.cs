using ArpgBase.Core;

namespace ArpgBase.Quests;

public static class QuestTexts
{
    public static string DescribeReward(QuestReward reward, GameCatalog catalog)
    {
        var text = $"{reward.Experience:N0} de XP  •  {reward.Gold:N0} de ouro";
        return reward.EssenceId is { } essenceId
            ? $"{text}  •  {catalog.GetEssence(essenceId).Name} ×{reward.EssenceAmount}"
            : text;
    }
}
