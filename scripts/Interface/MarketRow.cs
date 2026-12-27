using ArpgBase.Core;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketRow : HBoxContainer
{
    private static readonly Vector2 SlotSize = new(46f, 46f);
    private static readonly Color DetailColor = new(0.7f, 0.68f, 0.78f);
    private static readonly Color PriceColor = new(1f, 0.83f, 0.4f);

    private readonly ItemSlotButton _slotButton = new();
    private readonly Label _nameLabel = CreateText(14);
    private readonly Label _detailLabel = CreateText(12);
    private readonly Label _priceLabel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right,
        CustomMinimumSize = new Vector2(96f, 0f),
        Modulate = PriceColor
    };

    private readonly Button _actionButton = new()
    {
        FocusMode = FocusModeEnum.None,
        CustomMinimumSize = new Vector2(96f, 32f),
        SizeFlagsVertical = SizeFlags.ShrinkCenter
    };

    private Action? _act;

    public void Initialize(ItemTooltip tooltip)
    {
        AddThemeConstantOverride("separation", 8);
        _slotButton.Initialize(SlotSize);
        _slotButton.Hovered += tooltip.Track;
        _detailLabel.Modulate = DetailColor;
        _priceLabel.AddThemeFontSizeOverride("font_size", 14);
        _actionButton.AddThemeFontSizeOverride("font_size", 13);
        _actionButton.Pressed += () => _act?.Invoke();
        var texts = new VBoxContainer
        {
            Alignment = AlignmentMode.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        texts.AddThemeConstantOverride("separation", 0);
        texts.AddChild(_nameLabel);
        texts.AddChild(_detailLabel);
        AddChild(_slotButton);
        AddChild(texts);
        AddChild(_priceLabel);
        AddChild(_actionButton);
    }

    public void Display(ItemInstance item, string detail, long price, GameCatalog catalog)
    {
        _slotButton.Display(item, catalog);
        _nameLabel.Text = catalog.GetItem(item.DefinitionId).Name;
        _nameLabel.Modulate = Color.FromHtml(catalog.GetRarity(item.RarityId).ColorHex);
        _detailLabel.Text = Localize($"Nível {item.ItemLevel}  •  {detail}");
        _priceLabel.Text = $"{price:N0}";
        Visible = true;
    }

    public void OfferAction(string text, Action act, string? blockReason = null)
    {
        _act = act;
        _actionButton.Text = text;
        _actionButton.Disabled = blockReason is not null;
        _actionButton.TooltipText = blockReason ?? string.Empty;
    }

    private static Label CreateText(int fontSize)
    {
        var label = new Label
        {
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }
}
