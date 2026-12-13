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

    public static string DescribeCharging(EffectPotionRules rules)
    {
        return $"Cada uso gasta {rules.ChargesPerUse} cargas. Abates dão {rules.ChargesPerKill}, elites {rules.ChargesPerEliteKill}, "
            + $"e cada 10% da vida de um chefe dá {rules.ChargesPerBossTenth}. A fonte enche tudo.";
    }

    public static string DescribeEffect(EffectPotionDefinition potion)
    {
        return $"+{potion.Bonus * 100f:0}% {EffectNames.GetValueOrDefault(potion.Stat, potion.Stat.ToString())}";
    }
}
