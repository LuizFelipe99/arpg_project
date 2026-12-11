using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterPanel : PanelContainer
{
    private const string NoBonus = "—";

    private static readonly Color HeadingColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color BonusColor = new(0.5f, 0.85f, 0.55f);
    private static readonly Color MutedColor = new(0.55f, 0.53f, 0.61f);

    private static readonly StatSection[] OffensiveSections =
    [
        new("Ataque",
        [
            new("Dano", stats => $"{stats.Damage:0}", StatType.Damage),
            new("Velocidade", stats => $"{stats.AttacksPerSecond:0.00}", StatType.ClassSpeed),
            new("Chance crítica", stats => $"{stats.CriticalChance * 100f:0.#}%", StatType.CriticalChance),
            new("Dano crítico", stats => $"{stats.CriticalDamageMultiplier * 100f:0}%", StatType.CriticalDamage),
            new("Dano de habilidade", stats => $"+{stats.SkillDamageBonus * 100f:0.#}%", StatType.SkillDamage),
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
        ]),
        new("Movimento",
        [
            new("Velocidade", stats => $"{stats.MoveSpeed:0}", StatType.MoveSpeed)
        ])
    ];

    private readonly Dictionary<StatRow, (Label Total, Label Bonus)> _labelsByRow = [];
    private readonly List<AttributeRow> _attributeRows = [];

    [Export] private Label _titleLabel = null!;
    [Export] private Label _experienceLabel = null!;
    [Export] private Label _pointsLabel = null!;
    [Export] private VBoxContainer _attributeList = null!;
    [Export] private Label _attributeDetailsLabel = null!;
    [Export] private Button _switchButton = null!;
    [Export] private Button _skinButton = null!;
    [Export] private Button _resetButton = null!;
    [Export] private Button _closeButton = null!;
    [Export] private GridContainer _offensiveGrid = null!;
    [Export] private GridContainer _defensiveGrid = null!;

    private Character _character = null!;

    public event Action? CharacterSwitchRequested;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        foreach (var attribute in catalog.Attributes)
        {
            AddAttributeRow(attribute);
        }

        AddSections(_offensiveGrid, OffensiveSections);
        AddSections(_defensiveGrid, DefensiveSections);
        _switchButton.Pressed += () => CharacterSwitchRequested?.Invoke();
        _skinButton.Pressed += character.WearNextSkin;
        _resetButton.Pressed += character.ResetAttributes;
        _closeButton.Pressed += () => Visible = false;
        character.Changed += RefreshWhenVisible;
        VisibilityChanged += RefreshWhenVisible;
    }

    private static StatRow CreateElementRow(string label, Element element)
    {
        return new StatRow(
            label,
            stats => $"+{stats.GetElementBonus(element) * 100f:0.#}%",
            ElementStats.FindDamageStat(element));
    }

    private void AddAttributeRow(AttributeDefinition attribute)
    {
        var attributeRow = new AttributeRow();
        attributeRow.Initialize(attribute, attribute.Attribute == _character.Class.PrimaryAttribute);
        attributeRow.InvestRequested += _character.InvestAttribute;
        attributeRow.MouseEntered += () => DescribeAttribute(attribute);
        _attributeRows.Add(attributeRow);
        _attributeList.AddChild(attributeRow);
    }

    private void DescribeAttribute(AttributeDefinition attribute)
    {
        var effectLines = attribute.Effects
            .Select(effect => StatFormatter.Describe(
                new StatRoll(_character.Class.ResolveStat(effect.Stat), effect.ValuePerPoint)));
        var description = $"{attribute.Name}: {attribute.Description}\nPor ponto:\n{string.Join("\n", effectLines)}";
        var characterClass = _character.Class;
        _attributeDetailsLabel.Text = attribute.Attribute == characterClass.PrimaryAttribute
            ? $"{description}\n+{characterClass.DamagePerPrimaryPoint * 100f:0.##}% de dano total ({characterClass.Name})"
            : description;
    }

    private void AddSections(GridContainer grid, StatSection[] sections)
    {
        AddRow(grid, new RowTexts("", "Total", "Bônus"), MutedColor);
        foreach (var section in sections)
        {
            AddRow(grid, new RowTexts(section.Title, "", ""), HeadingColor);
            foreach (var row in section.Rows)
            {
                var classRow = ResolveClassRow(row);
                _labelsByRow[classRow] = AddRow(grid, new RowTexts(classRow.Label, "", ""), Colors.White);
            }
        }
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
        label.AddThemeFontSizeOverride("font_size", 13);
        grid.AddChild(label);
        return label;
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        var availablePoints = _character.AvailableAttributePoints;
        _titleLabel.Text = $"{_character.Class.Name}  •  Nível {_character.Level}";
        _experienceLabel.Text = $"Experiência: {_character.Experience:0} / {_character.ExperienceToNextLevel:0}";
        _skinButton.Text = $"Aparência: {_character.Skin.Name}";
        _pointsLabel.Text = $"Pontos: {availablePoints}";
        foreach (var attributeRow in _attributeRows)
        {
            attributeRow.Refresh(_character, availablePoints > 0);
        }

        foreach (var (row, labels) in _labelsByRow)
        {
            labels.Total.Text = row.FormatTotal(_character.Stats);
            labels.Bonus.Text = DescribeBonus(row);
            labels.Bonus.Modulate = labels.Bonus.Text == NoBonus ? MutedColor : BonusColor;
        }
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
