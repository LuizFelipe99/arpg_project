using ArpgBase.Combat;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Interface;

public partial class BossBar : VBoxContainer
{
    [Export] private Label _nameLabel = null!;
    [Export] private ProgressBar _healthBar = null!;

    private EnemyHorde _horde = null!;

    public void Initialize(EnemyHorde horde)
    {
        _horde = horde;
    }

    public override void _Process(double delta)
    {
        var boss = _horde.Boss;
        Visible = boss is { IsAwake: true };
        if (boss is null)
        {
            return;
        }

        _nameLabel.Text = $"{DescribeBoss(boss)}\n{DescribeAttack(boss)}{DescribeResistances(boss)}";
        _healthBar.Value = boss.HealthRatio;
    }

    private static string DescribeAttack(Boss boss)
    {
        return Localize($"Ataca com: {ElementNames.Describe(boss.Definition.AttackElement)}");
    }

    private static string DescribeResistances(Boss boss)
    {
        var resistances = Enum.GetValues<Element>()
            .Select(element => (Element: element, Resistance: boss.GetResistance(element)))
            .Where(entry => entry.Resistance != 0f)
            .ToList();
        var resisted = resistances.Where(entry => entry.Resistance > 0f).Select(DescribeEntry).ToList();
        var weak = resistances.Where(entry => entry.Resistance < 0f).Select(DescribeEntry).ToList();
        var resistedPart = resisted.Count > 0 ? Localize($"  •  Resiste: {string.Join(", ", resisted)}") : string.Empty;
        var weakPart = weak.Count > 0 ? Localize($"  •  Fraco: {string.Join(", ", weak)}") : string.Empty;
        return resistedPart + weakPart;
    }

    private static string DescribeEntry((Element Element, float Resistance) entry)
    {
        return $"{ElementNames.Describe(entry.Element)} {MathF.Abs(entry.Resistance) * 100f:0}%";
    }

    private static string DescribeBoss(Boss boss)
    {
        if (boss.IsShielded)
        {
            return Localize($"{boss.Definition.Name}  •  PROTEGIDO");
        }

        if (boss.IsVulnerable)
        {
            return Localize($"{boss.Definition.Name}  •  VULNERÁVEL (+50% de dano)");
        }

        var heatPart = boss.IsHeating ? Localize($"  •  Calor {boss.Heat * 100f:0}%") : string.Empty;
        return Localize($"{boss.Definition.Name}  •  Fase {boss.Phase}") + heatPart;
    }
}
