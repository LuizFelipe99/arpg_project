using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterAttributeList : VBoxContainer
{
    private const float UsageWidth = 280f;
    private static string UsageText => Localize("Passe o mouse para ver o efeito. Shift + clique investe 5.");

    private static readonly Color PointsColor = new(1f, 0.85f, 0.4f);

    private readonly List<AttributeRow> _attributeRows = [];
    private readonly Label _pointsLabel = new();

    private Character _character = null!;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        AddThemeConstantOverride("separation", 2);
        _pointsLabel.AddThemeColorOverride("font_color", PointsColor);
        _pointsLabel.AddThemeFontSizeOverride("font_size", 15);
        AddChild(_pointsLabel);
        foreach (var attribute in catalog.Attributes)
        {
            AddAttributeRow(attribute);
        }

        var usageLabel = new Label
        {
            Text = UsageText,
            Visible = !MobilePlatform.IsActive,
            Modulate = new Color(1f, 1f, 1f, 0.55f),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(UsageWidth, 0f)
        };
        usageLabel.AddThemeFontSizeOverride("font_size", 12);
        AddChild(usageLabel);
    }

    public void Refresh()
    {
        var availablePoints = _character.AvailableAttributePoints;
        _pointsLabel.Text = Localize($"Pontos de atributo: {availablePoints} de {_character.EarnedAttributePoints}");
        foreach (var attributeRow in _attributeRows)
        {
            attributeRow.Refresh(_character, availablePoints > 0);
        }
    }

    private void AddAttributeRow(AttributeDefinition attribute)
    {
        var attributeRow = new AttributeRow();
        attributeRow.Initialize(attribute, attribute.Attribute == _character.Class.PrimaryAttribute);
        attributeRow.InvestRequested += _character.InvestAttribute;
        attributeRow.Describe(DescribeAttribute(attribute));
        _attributeRows.Add(attributeRow);
        AddChild(attributeRow);
    }

    private string DescribeAttribute(AttributeDefinition attribute)
    {
        var effectLines = attribute.Effects
            .Select(effect => StatFormatter.Describe(
                new StatRoll(_character.Class.ResolveStat(effect.Stat), effect.ValuePerPoint)));
        var description = Localize($"{attribute.Name}: {attribute.Description}\nPor ponto:\n{string.Join("\n", effectLines)}");
        var characterClass = _character.Class;
        return attribute.Attribute == characterClass.PrimaryAttribute
            ? Localize($"{description}\n+{characterClass.DamagePerPrimaryPoint * 100f:0.##}% de dano total ({characterClass.Name})")
            : description;
    }
}
