using ArpgBase.Core;

namespace ArpgBase.Quests;

public static class QuestTexts
{
    public static string DescribeReward(QuestReward reward, GameCatalog catalog)
    {
        var parts = new List<string> { Localize($"{reward.Experience:N0} de XP"), Localize($"{reward.Gold:N0} de ouro") };
        if (reward.EssenceId is { } essenceId)
        {
            parts.Add($"{catalog.GetEssence(essenceId).Name} ×{reward.EssenceAmount}");
        }

        if (reward.Equipment is { } equipment)
        {
            parts.Add(Localize($"equipamento {catalog.GetRarity(equipment.RarityId).Name} para a sua peça mais fraca"));
        }

        return string.Join("  •  ", parts);
    }
}
