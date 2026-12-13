using ArpgBase.Items;

namespace ArpgBase.Interface;

public static class EffectPotionTexts
{
    private static readonly Dictionary<StatType, string> EffectNames = new()
    {
        [StatType.MoveSpeed] = "de velocidade de movimento",
        [StatType.AttackSpeed] = "de velocidade de ataque",
        [StatType.CastSpeed] = "de velocidade de conjuração",
        [StatType.DamageBoost] = "de dano"
    };

    public static string DescribeEffect(EffectPotionDefinition potion)
    {
        return $"+{potion.Bonus * 100f:0}% {EffectNames.GetValueOrDefault(potion.Stat, potion.Stat.ToString())}";
    }
}
