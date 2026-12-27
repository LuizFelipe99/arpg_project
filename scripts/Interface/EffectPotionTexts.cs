using ArpgBase.Items;

namespace ArpgBase.Interface;

public static class EffectPotionTexts
{
    private static readonly Dictionary<StatType, string> EffectNames = new()
    {
        [StatType.MoveSpeed] = Localizable("de velocidade de movimento"),
        [StatType.AttackSpeed] = Localizable("de velocidade de ataque"),
        [StatType.CastSpeed] = Localizable("de velocidade de conjuração"),
        [StatType.DamageBoost] = Localizable("de dano")
    };

    public static string DescribeCharging(EffectPotionRules rules)
    {
        return Localize($"Cada uso gasta {rules.ChargesPerUse} cargas. Abates dão {rules.ChargesPerKill}, elites {rules.ChargesPerEliteKill}, "
            + $"e cada 10% da vida de um chefe dá {rules.ChargesPerBossTenth}. A fonte enche tudo.");
    }

    public static string DescribeEffect(EffectPotionDefinition potion)
    {
        return $"+{potion.Bonus * 100f:0}% {Localize(EffectNames.GetValueOrDefault(potion.Stat, potion.Stat.ToString()))}";
    }
}
