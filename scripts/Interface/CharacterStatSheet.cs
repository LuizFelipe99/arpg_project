using ArpgBase.Combat;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterStatSheet : VBoxContainer
{
    private const string NoBonus = "—";
    private const int FontSize = 14;
    private const int ColumnSpacing = 10;
    private const float MinimumTotalWidth = 40f;
    private const float BonusColumnWidth = 56f;

    private static string[] TabTitles => [Localize("Base"), Localize("Ofensivo"), Localize("Defensivo")];
    private static readonly Color HeadingColor = InterfacePalette.Portal;
    private static readonly Color BonusColor = new(0.5f, 0.85f, 0.55f);
    private static readonly Color MutedColor = InterfacePalette.Muted;

    private static StatSection[] BaseSections =>
    [
        new(Localize("Resumo"),
        [
            new(Localize("Vida máxima"), stats => $"{stats.MaximumHealth:0}", StatType.MaximumHealth),
            new(Localize("Mana máxima"), stats => $"{stats.MaximumMana:0}", StatType.MaximumMana),
            new(Localize("Dano"), stats => $"{stats.Damage:0}", StatType.Damage),
            new(Localize("Velocidade"), stats => $"{stats.AttacksPerSecond:0.00}", StatType.ClassSpeed),
            new(Localize("Armadura"), stats => $"{stats.Armor:0}", StatType.Armor),
            new(Localize("Movimento"), stats => $"{stats.MoveSpeed:0}", StatType.MoveSpeed)
        ])
    ];

    private static StatSection[] OffensiveSections =>
    [
        new(Localize("Ataque"),
        [
            new(Localize("Dano"), stats => $"{stats.Damage:0}", StatType.Damage),
            new(Localize("Velocidade"), stats => $"{stats.AttacksPerSecond:0.00}", StatType.ClassSpeed),
            new(Localize("Chance crítica"), stats => $"{stats.CriticalChance * 100f:0.#}%", StatType.CriticalChance),
            new(Localize("Dano crítico"), stats => $"{stats.CriticalDamageMultiplier * 100f:0}%", StatType.CriticalDamage),
            new(Localize("Dano de habilidade"), stats => $"+{stats.SkillDamageBonus * 100f:0.#}%", StatType.SkillDamage),
            new(Localize("Redução de recarga"), DescribeCooldownReduction, StatType.CooldownReduction),
            new(Localize("Projéteis"), stats => $"{stats.ProjectileCount}", StatType.ProjectileCount)
        ]),
        new(Localize("Bônus elemental"),
        [
            CreateElementRow(Localize("Físico"), Element.Physical),
            CreateElementRow(Localize("Fogo"), Element.Fire),
            CreateElementRow(Localize("Gelo"), Element.Ice),
            CreateElementRow(Localize("Raio"), Element.Lightning),
            CreateElementRow(Localize("Morte"), Element.Death),
            CreateElementRow(Localize("Veneno"), Element.Poison)
        ])
    ];

    private static StatSection MinionSection => new(Localize("Invocações"),
    [
        CreateMinionCountRow(StatType.MinionSkeletons),
        CreateMinionCountRow(StatType.MinionArchers),
        CreateMinionCountRow(StatType.MinionMages),
        CreateMinionPowerRow(Localize("Dano"), StatType.MinionDamage),
        CreateMinionPowerRow(Localize("Velocidade"), StatType.MinionAttackSpeed),
        CreateMinionPowerRow(Localize("Vida"), StatType.MinionHealth)
    ]);

    private static StatSection[] DefensiveSections =>
    [
        new(Localize("Sobrevivência"),
        [
            new(Localize("Vida máxima"), stats => $"{stats.MaximumHealth:0}", StatType.MaximumHealth),
            new(Localize("Vida por segundo"), stats => $"{stats.HealthRegeneration:0.0}", StatType.HealthRegeneration),
            new(Localize("Vida por abate"), stats => $"{stats.LifeOnKill:0.#}", StatType.LifeOnKill),
            new(Localize("Vida por acerto"), stats => $"{stats.LifeOnHit:0.#}", StatType.LifeOnHit),
            new(Localize("Armadura"), stats => $"{stats.Armor:0} (-{stats.ArmorDamageReduction * 100f:0}%)", StatType.Armor),
            new(Localize("Redução de dano"), stats => $"{stats.DamageReduction * 100f:0}%", null),
            new(Localize("Chance de bloqueio"), stats => $"{stats.BlockChance * 100f:0.#}%", StatType.BlockChance)
        ]),
        new(Localize($"Resistências (máximo {DamageFormula.MaximumResistance * 100f:0}%)"),
            ElementStats.ResistibleElements.Select(CreateResistanceRow).ToArray()),
        new(Localize("Mana"),
        [
            new(Localize("Mana máxima"), stats => $"{stats.MaximumMana:0}", StatType.MaximumMana),
            new(Localize("Mana por segundo"), stats => $"{stats.ManaRegeneration:0.0}", StatType.ManaRegeneration)
        ])
    ];

    private readonly List<(StatRow Row, Label Total, Label Bonus)> _rowLabels = [];
    private readonly List<VBoxContainer> _tabPages = [];
    private readonly PanelTabs _tabs = new();

    private Character _character = null!;

    public void Initialize(Character character)
    {
        _character = character;
        AddThemeConstantOverride("separation", 6);
        _tabs.Initialize(TabTitles, 0);
        foreach (var tabButton in _tabs.GetChildren().OfType<Button>())
        {
            tabButton.AddThemeFontSizeOverride("font_size", 13);
        }

        _tabs.TabSelected += ShowTab;
        AddChild(_tabs);
        StatSection[] offensiveSections = character.Class.CommandsMinions
            ? [.. OffensiveSections, MinionSection]
            : OffensiveSections;
        foreach (var sections in new[] { BaseSections, offensiveSections, DefensiveSections })
        {
            _tabPages.Add(CreatePage(sections));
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
        return stats.IsCooldownReductionCapped ? Localize($"{reduction} (limite)") : reduction;
    }

    private static StatRow CreateElementRow(string label, Element element)
    {
        return new StatRow(
            label,
            stats => $"+{stats.GetElementBonus(element) * 100f:0.#}%",
            ElementStats.FindDamageStat(element));
    }

    private static StatRow CreateResistanceRow(Element element)
    {
        return new StatRow(
            ElementNames.Describe(element),
            stats => $"{stats.GetResistance(element) * 100f:0.#}%",
            ElementStats.FindResistanceStat(element),
            stats => stats.GetUncappedResistance(element));
    }

    private static StatRow CreateMinionCountRow(StatType stat)
    {
        return new StatRow(StatFormatter.GetLabel(stat), stats => $"+{stats.GetBonus(stat):0}", stat);
    }

    private static StatRow CreateMinionPowerRow(string label, StatType stat)
    {
        return new StatRow(label, stats => $"+{stats.GetBonus(stat) * 100f:0.#}%", stat);
    }

    private void ShowTab(int tabIndex)
    {
        _tabs.Select(tabIndex);
        for (var pageIndex = 0; pageIndex < _tabPages.Count; pageIndex++)
        {
            _tabPages[pageIndex].Visible = pageIndex == tabIndex;
        }
    }

    private VBoxContainer CreatePage(StatSection[] sections)
    {
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 1);
        var (totalHeading, bonusHeading) = AddRow(page, string.Empty);
        totalHeading.Text = Localize("Total");
        bonusHeading.Text = Localize("Bônus");
        foreach (var section in sections)
        {
            page.AddChild(CreateLabel(section.Title, HeadingColor));
            foreach (var row in section.Rows)
            {
                var classRow = ResolveClassRow(row);
                var (totalLabel, bonusLabel) = AddRow(page, classRow.Label);
                _rowLabels.Add((classRow, totalLabel, bonusLabel));
            }
        }

        AddChild(page);
        return page;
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

    private static (Label Total, Label Bonus) AddRow(VBoxContainer page, string name)
    {
        var nameLabel = CreateLabel(name, Colors.White);
        nameLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        nameLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        var totalLabel = CreateValueLabel(MinimumTotalWidth, Colors.White);
        var bonusLabel = CreateValueLabel(BonusColumnWidth, MutedColor);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", ColumnSpacing);
        row.AddChild(nameLabel);
        row.AddChild(totalLabel);
        row.AddChild(bonusLabel);
        page.AddChild(row);
        return (totalLabel, bonusLabel);
    }

    private static Label CreateValueLabel(float width, Color color)
    {
        var label = CreateLabel(string.Empty, color);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        label.CustomMinimumSize = new Vector2(width, 0f);
        return label;
    }

    private static Label CreateLabel(string text, Color color)
    {
        var label = new Label { Text = text, Modulate = color };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        return label;
    }

    private string DescribeBonus(StatRow row)
    {
        var bonus = row.ReadBonus?.Invoke(_character.Stats)
            ?? (row.BonusStat is { } bonusStat ? _character.Stats.GetBonus(bonusStat) : 0f);
        return bonus > 0f ? StatFormatter.DescribeBonus(row.BonusStat!.Value, MathF.Round(bonus, 3)) : NoBonus;
    }

    private sealed record StatRow(string Label, Func<CharacterStats, string> FormatTotal, StatType? BonusStat, Func<CharacterStats, float>? ReadBonus = null);

    private sealed record StatSection(string Title, StatRow[] Rows);
}
