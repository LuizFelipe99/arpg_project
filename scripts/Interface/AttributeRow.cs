using ArpgBase.Interface.Theming;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class AttributeRow : HBoxContainer
{
    private const int FastInvestmentPoints = 5;
    private const int NameFontSize = 15;
    private const int ValueFontSize = 16;

    private static readonly Color PrimaryColor = InterfacePalette.Portal;
    private static readonly Color ImprovedColor = new(0.5f, 0.85f, 0.55f);

    private readonly Button _investButton = new();
    private readonly Label _valueLabel = new();

    private AttributeDefinition _attribute = null!;

    public event Action<CharacterAttribute, int>? InvestRequested;

    public void Initialize(AttributeDefinition attribute, bool isPrimary)
    {
        _attribute = attribute;
        MouseFilter = MouseFilterEnum.Pass;
        AddThemeConstantOverride("separation", 12);
        _investButton.Text = "+";
        _investButton.CustomMinimumSize = new Vector2(30f, 28f);
        _investButton.FocusMode = FocusModeEnum.None;
        _investButton.MouseFilter = MouseFilterEnum.Pass;
        _investButton.Pressed += RequestInvestment;
        var nameLabel = new Label
        {
            Text = isPrimary ? $"{attribute.Name} ★" : attribute.Name,
            Modulate = isPrimary ? PrimaryColor : Colors.White,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center
        };
        nameLabel.AddThemeFontSizeOverride("font_size", NameFontSize);
        _valueLabel.CustomMinimumSize = new Vector2(52f, 0f);
        _valueLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _valueLabel.VerticalAlignment = VerticalAlignment.Center;
        _valueLabel.AddThemeFontSizeOverride("font_size", ValueFontSize);
        AddChild(_investButton);
        AddChild(nameLabel);
        AddChild(_valueLabel);
    }

    public void Describe(string description)
    {
        TooltipText = description;
        _investButton.TooltipText = description;
    }

    public void Refresh(Character character, bool hasAvailablePoints)
    {
        var totalValue = character.Stats.GetAttributeValue(_attribute.Attribute);
        var isImprovedByItems = totalValue > character.Attributes.GetValue(_attribute.Attribute);
        _investButton.Disabled = !hasAvailablePoints;
        _valueLabel.Text = totalValue.ToString();
        _valueLabel.Modulate = isImprovedByItems ? ImprovedColor : Colors.White;
    }

    private void RequestInvestment()
    {
        var points = Input.IsKeyPressed(Key.Shift) ? FastInvestmentPoints : 1;
        InvestRequested?.Invoke(_attribute.Attribute, points);
    }
}
