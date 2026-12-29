namespace ArpgBase.Items;

public static class StatFormatter
{
    private static readonly Dictionary<StatType, (string Label, bool IsPercentage)> Formats = new()
    {
        [StatType.Damage] = (Localizable("Dano"), false),
        [StatType.AttackSpeed] = (Localizable("Velocidade de ataque"), true),
        [StatType.CriticalChance] = (Localizable("Chance crítica"), true),
        [StatType.MaximumHealth] = (Localizable("Vida máxima"), false),
        [StatType.MoveSpeed] = (Localizable("Velocidade de movimento"), true),
        [StatType.LifeOnKill] = (Localizable("Vida por abate"), false),
        [StatType.ProjectileCount] = (Localizable("Projéteis"), false),
        [StatType.MaximumMana] = (Localizable("Mana máxima"), false),
        [StatType.ManaRegeneration] = (Localizable("Mana por segundo"), false),
        [StatType.Armor] = (Localizable("Armadura"), false),
        [StatType.BlockChance] = (Localizable("Chance de bloqueio"), true),
        [StatType.FireDamage] = (Localizable("Dano de Fogo"), true),
        [StatType.IceDamage] = (Localizable("Dano de Gelo"), true),
        [StatType.LightningDamage] = (Localizable("Dano de Raio"), true),
        [StatType.DeathDamage] = (Localizable("Dano de Morte"), true),
        [StatType.PoisonDamage] = (Localizable("Dano de Veneno"), true),
        [StatType.Strength] = (Localizable("Força"), false),
        [StatType.Dexterity] = (Localizable("Destreza"), false),
        [StatType.Intelligence] = (Localizable("Inteligência"), false),
        [StatType.Energy] = (Localizable("Energia"), false),
        [StatType.Vitality] = (Localizable("Vitalidade"), false),
        [StatType.SkillDamage] = (Localizable("Dano de habilidade"), true),
        [StatType.CriticalDamage] = (Localizable("Dano crítico"), true),
        [StatType.HealthRegeneration] = (Localizable("Vida por segundo"), false),
        [StatType.PhysicalDamage] = (Localizable("Dano Físico"), true),
        [StatType.CastSpeed] = (Localizable("Velocidade de conjuração"), true),
        [StatType.ClassSpeed] = (Localizable("Velocidade da classe"), true),
        [StatType.LifeOnHit] = (Localizable("Vida por acerto"), false),
        [StatType.HealthPotionHealing] = (Localizable("Cura das poções de vida"), true),
        [StatType.ManaPotionHealing] = (Localizable("Mana das poções de mana"), true),
        [StatType.HealthPotionCapacity] = (Localizable("Poções de vida carregadas"), false),
        [StatType.ManaPotionCapacity] = (Localizable("Poções de mana carregadas"), false),
        [StatType.CooldownReduction] = (Localizable("Redução de recarga"), true),
        [StatType.AllSkillLevels] = (Localizable("nível em todas as magias"), false),
        [StatType.FireSkillLevels] = (Localizable("nível nas magias de Fogo"), false),
        [StatType.IceSkillLevels] = (Localizable("nível nas magias de Gelo"), false),
        [StatType.LightningSkillLevels] = (Localizable("nível nas magias de Raio"), false),
        [StatType.DeathSkillLevels] = (Localizable("nível nas magias de Morte"), false),
        [StatType.PoisonSkillLevels] = (Localizable("nível nas magias de Veneno"), false),
        [StatType.PhysicalSkillLevels] = (Localizable("nível nas magias Físicas"), false),
        [StatType.ResistancePenetration] = (Localizable("Ignora resistência"), true),
        [StatType.MinionSkeletons] = (Localizable("Esqueletos invocados"), false),
        [StatType.MinionArchers] = (Localizable("Arqueiros invocados"), false),
        [StatType.MinionMages] = (Localizable("Magos invocados"), false),
        [StatType.MinionDamage] = (Localizable("Dano das invocações"), true),
        [StatType.MinionAttackSpeed] = (Localizable("Velocidade de ataque das invocações"), true),
        [StatType.MinionHealth] = (Localizable("Vida das invocações"), true),
        [StatType.FireResistance] = (Localizable("Resistência a Fogo"), true),
        [StatType.IceResistance] = (Localizable("Resistência a Gelo"), true),
        [StatType.LightningResistance] = (Localizable("Resistência a Raio"), true),
        [StatType.DeathResistance] = (Localizable("Resistência a Morte"), true),
        [StatType.PoisonResistance] = (Localizable("Resistência a Veneno"), true),
        [StatType.AllResistances] = (Localizable("Todas as resistências"), true),
        [StatType.DamageBoost] = (Localizable("Dano total"), true)
    };

    public static string Describe(StatRoll roll)
    {
        return $"{DescribeBonus(roll.Stat, roll.Value)} {GetLabel(roll.Stat)}";
    }

    public static string GetLabel(StatType stat) => Localize(Formats[stat].Label);

    public static bool IsPercentage(StatType stat) => Formats[stat].IsPercentage;

    public static decimal ReadDisplayed(StatType stat, decimal displayedValue)
    {
        return IsPercentage(stat) ? displayedValue / 100m : displayedValue;
    }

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
