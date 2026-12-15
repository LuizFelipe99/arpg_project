using ArpgBase.Combat;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterStatSheet : VBoxContainer
{
    private const string NoBonus = "—";
    private const int FontSize = 14;

    private static readonly string[] TabTitles = ["Base", "Ofensivo", "Defensivo"];
    private static readonly Color HeadingColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color BonusColor = new(0.5f, 0.85f, 0.55f);
    private static readonly Color MutedColor = new(0.55f, 0.53f, 0.61f);

    private static readonly StatSection[] BaseSections =
    [
        new("Resumo",
        [
            new("Vida máxima", stats => $"{stats.MaximumHealth:0}", StatType.MaximumHealth),
            new("Mana máxima", stats => $"{stats.MaximumMana:0}", StatType.MaximumMana),
            new("Dano", stats => $"{stats.Damage:0}", StatType.Damage),
            new("Velocidade", stats => $"{stats.AttacksPerSecond:0.00}", StatType.ClassSpeed),
            new("Armadura", stats => $"{stats.Armor:0}", StatType.Armor),
            new("Movimento", stats => $"{stats.MoveSpeed:0}", StatType.MoveSpeed)
        ])
    ];

    private static readonly StatSection[] OffensiveSections =
    [
        new("Ataque",
        [
            new("Dano", stats => $"{stats.Damage:0}", StatType.Damage),
            new("Velocidade", stats => $"{stats.AttacksPerSecond:0.00}", StatType.ClassSpeed),
            new("Chance crítica", stats => $"{stats.CriticalChance * 100f:0.#}%", StatType.CriticalChance),
            new("Dano crítico", stats => $"{stats.CriticalDamageMultiplier * 100f:0}%", StatType.CriticalDamage),
            new("Dano de habilidade", stats => $"+{stats.SkillDamageBonus * 100f:0.#}%", StatType.SkillDamage),
            new("Redução de recarga", DescribeCooldownReduction, StatType.CooldownReduction),
            new("Projéteis", stats => $"{stats.ProjectileCount}", StatType.ProjectileCount)
        ]),
        new("Bônus elemental",
        [
            CreateElementRow("Físico", Element.Physical),
            CreateElementRow("Fogo", Element.Fire),
            CreateElementRow("Gelo", Element.Ice),
            CreateElementRow("Raio", Element.Lightning),
            CreateElementRow("Morte", Element.Death),
            CreateElementRow("Veneno", Element.Poison)
        ])
    ];

    private static readonly StatSection[] DefensiveSections =
    [
        new("Sobrevivência",
        [
            new("Vida máxima", stats => $"{stats.MaximumHealth:0}", StatType.MaximumHealth),
            new("Vida por segundo", stats => $"{stats.HealthRegeneration:0.0}", StatType.HealthRegeneration),
            new("Vida por abate", stats => $"{stats.LifeOnKill:0.#}", StatType.LifeOnKill),
            new("Vida por acerto", stats => $"{stats.LifeOnHit:0.#}", StatType.LifeOnHit),
            new("Armadura", stats => $"{stats.Armor:0} (-{stats.ArmorDamageReduction * 100f:0}%)", StatType.Armor),
            new("Redução de dano", stats => $"{stats.DamageReduction * 100f:0}%", null),
            new("Chance de bloqueio", stats => $"{stats.BlockChance * 100f:0.#}%", StatType.BlockChance)
        ]),
        new("Mana",
        [
            new("Mana máxima", stats => $"{stats.MaximumMana:0}", StatType.MaximumMana),
            new("Mana por segundo", stats => $"{stats.ManaRegeneration:0.0}", StatType.ManaRegeneration)
        ])
    ];

    private readonly List<(StatRow Row, Label Total, Label Bonus)> _rowLabels = [];
    private readonly List<GridContainer> _tabGrids = [];
    private readonly PanelTabs _tabs = new();

    private Character _character = null!;

    public void Initialize(Character character)
    {
        _character = character;
        AddThemeConstantOverride("separation", 10);
        _tabs.Initialize(TabTitles, 0);
        foreach (var tabButton in _tabs.GetChildren().OfType<Button>())
        {
            tabButton.AddThemeFontSizeOverride("font_size", 13);
        }

        _tabs.TabSelected += ShowTab;
        AddChild(_tabs);
        foreach (var sections in new[] { BaseSections, OffensiveSections, DefensiveSections })
        {
            _tabGrids.Add(CreateGrid(sections));
        }

        ShowTab(0);
    }

    public void Refresh()
    {
        foreach (var (row, totalLabel, bonusLabel) in _rowLabels)
        {
            totalLabel.Text = row.FormatTotal(_character.Stats);
            bonusLabel.Text = DescribeBonus(row);
            bonusLabel.Modulate = bonusLabel.Text == NoBonus ? MutedColor : BonusColor;
        }
    }

    private static string DescribeCooldownReduction(CharacterStats stats)
    {
        var reduction = $"{stats.CooldownReduction * 100f:0.#}%";
        return stats.IsCooldownReductionCapped ? $"{reduction} (limite)" : reduction;
    }

    private static StatRow CreateElementRow(string label, Element element)
    {
        return new StatRow(
            label,
            stats => $"+{stats.GetElementBonus(element) * 100f:0.#}%",
            ElementStats.FindDamageStat(element));
    }

    private void ShowTab(int tabIndex)
    {
        _tabs.Select(tabIndex);
        for (var gridIndex = 0; gridIndex < _tabGrids.Count; gridIndex++)
        {
            _tabGrids[gridIndex].Visible = gridIndex == tabIndex;
        }
    }

    private GridContainer CreateGrid(StatSection[] sections)
    {
        var grid = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 24);
        grid.AddThemeConstantOverride("v_separation", 5);
        AddRow(grid, new RowTexts("", "Total", "Bônus"), MutedColor);
        foreach (var section in sections)
        {
            AddRow(grid, new RowTexts(section.Title, "", ""), HeadingColor);
            foreach (var row in section.Rows)
            {
                var classRow = ResolveClassRow(row);
                var (totalLabel, bonusLabel) = AddRow(grid, new RowTexts(classRow.Label, "", ""), Colors.White);
                _rowLabels.Add((classRow, totalLabel, bonusLabel));
            }
        }

        AddChild(grid);
        return grid;
    }

    private StatRow ResolveClassRow(StatRow row)
    {
        if (row.BonusStat != StatType.ClassSpeed)
        {
            return row;
        }

        var speedStat = _character.Class.SpeedStat;
        return row with { Label = SpeedTexts.DescribeRate(speedStat), BonusStat = speedStat };
    }

    private static (Label Total, Label Bonus) AddRow(GridContainer grid, RowTexts texts, Color nameColor)
    {
        var nameLabel = AddLabel(grid, texts.Name, HorizontalAlignment.Left, nameColor);
        nameLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return (AddLabel(grid, texts.Total, HorizontalAlignment.Right, Colors.White),
            AddLabel(grid, texts.Bonus, HorizontalAlignment.Right, MutedColor));
    }

    private static Label AddLabel(GridContainer grid, string text, HorizontalAlignment alignment, Color color)
    {
        var label = new Label { Text = text, HorizontalAlignment = alignment, Modulate = color };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        grid.AddChild(label);
        return label;
    }

    private string DescribeBonus(StatRow row)
    {
        var bonus = row.BonusStat is { } bonusStat ? _character.Stats.GetBonus(bonusStat) : 0f;
        return bonus > 0f ? StatFormatter.DescribeBonus(row.BonusStat!.Value, MathF.Round(bonus, 3)) : NoBonus;
    }

    private sealed record StatRow(string Label, Func<CharacterStats, string> FormatTotal, StatType? BonusStat);

    private sealed record StatSection(string Title, StatRow[] Rows);

    private readonly record struct RowTexts(string Name, string Total, string Bonus);
}
