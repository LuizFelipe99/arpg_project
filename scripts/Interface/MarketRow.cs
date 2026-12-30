using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketRow : HBoxContainer
{
    private const int MaximumDetailLines = 2;
    private const string GoldIconPath = "res://assets/sprites/gold.png";

    private static readonly Vector2 StackedButtonSize = new(96f, 28f);
    private static readonly Vector2 StackedIconSize = new(20f, 20f);
    private static readonly Vector2 SlotSize = new(46f, 46f);
    private static readonly Color DetailColor = InterfacePalette.Muted;
    private static readonly Color PriceColor = new(1f, 0.83f, 0.4f);

    private readonly ItemSlotButton _slotButton = new();
    private readonly Label _nameLabel = CreateText(14);
    private readonly Label _detailLabel = CreateText(12);
    private readonly Label _priceLabel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right,
        CustomMinimumSize = new Vector2(76f, 0f),
        Modulate = PriceColor,
        MouseFilter = MouseFilterEnum.Pass
    };

    private readonly TextureRect _currencyIcon = new()
    {
        CustomMinimumSize = new Vector2(26f, 26f),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ShrinkCenter
    };

    private readonly Button _actionButton = new()
    {
        FocusMode = FocusModeEnum.None,
        CustomMinimumSize = new Vector2(96f, 32f),
        SizeFlagsVertical = SizeFlags.ShrinkCenter
    };

    private Action? _act;

    public void Initialize(ItemTooltip tooltip, bool stacksPrice = false)
    {
        AddThemeConstantOverride("separation", 8);
        _slotButton.Initialize(SlotSize);
        _slotButton.Hovered += tooltip.Track;
        _detailLabel.Modulate = DetailColor;
        _detailLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detailLabel.MaxLinesVisible = MaximumDetailLines;
        _detailLabel.AddThemeConstantOverride("line_spacing", 0);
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
        if (stacksPrice)
        {
            AddChild(CreatePriceStack());
            return;
        }

        AddChild(_priceLabel);
        AddChild(_currencyIcon);
        AddChild(_actionButton);
    }

    private VBoxContainer CreatePriceStack()
    {
        _currencyIcon.CustomMinimumSize = StackedIconSize;
        _actionButton.CustomMinimumSize = StackedButtonSize;
        _priceLabel.CustomMinimumSize = Vector2.Zero;
        _priceLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var priceRow = MarketControls.CreateRow(_priceLabel, _currencyIcon);
        var stack = new VBoxContainer { Alignment = AlignmentMode.Center };
        stack.AddThemeConstantOverride("separation", 2);
        stack.AddChild(priceRow);
        stack.AddChild(_actionButton);
        return stack;
    }

    public void Display(ItemInstance item, string detail, GameCatalog catalog)
    {
        _slotButton.Display(item, catalog);
        _nameLabel.Text = catalog.GetItem(item.DefinitionId).Name;
        _nameLabel.Modulate = Color.FromHtml(catalog.GetRarity(item.RarityId).ColorHex);
        _detailLabel.Text = Localize($"Nível {item.ItemLevel}  •  {detail}");
        Visible = true;
    }

    public void DisplayPrice(long price, string? currencyId, GameCatalog catalog)
    {
        var currency = currencyId is null ? null : CurrencyDisplay.Find(currencyId, catalog);
        var iconPath = currency?.IconPath ?? GoldIconPath;
        _priceLabel.Text = $"{price:N0}";
        _currencyIcon.Texture = GD.Load<Texture2D>(iconPath);
        _priceLabel.TooltipText = _currencyIcon.TooltipText = MarketTexts.DescribePrice(price, currencyId, catalog);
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
