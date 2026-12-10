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

        _nameLabel.Text = DescribeBoss(boss);
        _healthBar.Value = boss.HealthRatio;
    }

    private static string DescribeBoss(Boss boss)
    {
        if (boss.IsShielded)
        {
            return $"{boss.Definition.Name}  •  PROTEGIDO";
        }

        return boss.IsVulnerable
            ? $"{boss.Definition.Name}  •  VULNERÁVEL (+50% de dano)"
            : $"{boss.Definition.Name}  •  Fase {boss.Phase}";
    }
}
