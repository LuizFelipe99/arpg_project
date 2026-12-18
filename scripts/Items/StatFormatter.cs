using System.Globalization;

namespace ArpgBase.Items;

public static class StatFormatter
{
    private static readonly CultureInfo DisplayCulture = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly Dictionary<StatType, (string Label, bool IsPercentage)> Formats = new()
    {
        [StatType.Damage] = ("Dano", false),
        [StatType.AttackSpeed] = ("Velocidade de ataque", true),
        [StatType.CriticalChance] = ("Chance crítica", true),
        [StatType.MaximumHealth] = ("Vida máxima", false),
        [StatType.MoveSpeed] = ("Velocidade de movimento", true),
        [StatType.LifeOnKill] = ("Vida por abate", false),
        [StatType.ProjectileCount] = ("Projéteis", false),
        [StatType.MaximumMana] = ("Mana máxima", false),
        [StatType.ManaRegeneration] = ("Mana por segundo", false),
        [StatType.Armor] = ("Armadura", false),
        [StatType.BlockChance] = ("Chance de bloqueio", true),
        [StatType.FireDamage] = ("Dano de Fogo", true),
        [StatType.IceDamage] = ("Dano de Gelo", true),
        [StatType.LightningDamage] = ("Dano de Raio", true),
        [StatType.DeathDamage] = ("Dano de Morte", true),
        [StatType.PoisonDamage] = ("Dano de Veneno", true),
        [StatType.Strength] = ("Força", false),
        [StatType.Dexterity] = ("Destreza", false),
        [StatType.Intelligence] = ("Inteligência", false),
        [StatType.Energy] = ("Energia", false),
        [StatType.Vitality] = ("Vitalidade", false),
        [StatType.SkillDamage] = ("Dano de habilidade", true),
        [StatType.CriticalDamage] = ("Dano crítico", true),
        [StatType.HealthRegeneration] = ("Vida por segundo", false),
        [StatType.PhysicalDamage] = ("Dano Físico", true),
        [StatType.CastSpeed] = ("Velocidade de conjuração", true),
        [StatType.ClassSpeed] = ("Velocidade da classe", true),
        [StatType.LifeOnHit] = ("Vida por acerto", false),
        [StatType.HealthPotionHealing] = ("Cura das poções de vida", true),
        [StatType.ManaPotionHealing] = ("Mana das poções de mana", true),
        [StatType.HealthPotionCapacity] = ("Poções de vida carregadas", false),
        [StatType.ManaPotionCapacity] = ("Poções de mana carregadas", false),
        [StatType.CooldownReduction] = ("Redução de recarga", true),
        [StatType.AllSkillLevels] = ("nível em todas as magias", false),
        [StatType.FireSkillLevels] = ("nível nas magias de Fogo", false),
        [StatType.IceSkillLevels] = ("nível nas magias de Gelo", false),
        [StatType.LightningSkillLevels] = ("nível nas magias de Raio", false),
        [StatType.DeathSkillLevels] = ("nível nas magias de Morte", false),
        [StatType.PoisonSkillLevels] = ("nível nas magias de Veneno", false),
        [StatType.PhysicalSkillLevels] = ("nível nas magias Físicas", false),
        [StatType.ResistancePenetration] = ("Ignora resistência", true),
        [StatType.DamageBoost] = ("Dano total", true)
    };

    public static string Describe(StatRoll roll)
    {
        return $"{DescribeBonus(roll.Stat, roll.Value)} {Formats[roll.Stat].Label}";
    }

    public static string GetLabel(StatType stat) => Formats[stat].Label;

    public static string DescribeBonus(StatType stat, float value)
    {
        var sign = value < 0f ? "-" : "+";
        return $"{sign}{FormatMagnitude(stat, value)}{GetUnit(stat)}";
    }

    public static string DescribeRange(StatType stat, StatBounds bounds)
    {
        return $"({FormatMagnitude(stat, bounds.Minimum)}–{FormatMagnitude(stat, bounds.Maximum)}{GetUnit(stat)})";
    }

    private static string FormatMagnitude(StatType stat, float value)
    {
        var displayedValue = Formats[stat].IsPercentage ? value * 100f : value;
        return Math.Abs(displayedValue).ToString("0.##", DisplayCulture);
    }

    private static string GetUnit(StatType stat) => Formats[stat].IsPercentage ? "%" : string.Empty;
}
