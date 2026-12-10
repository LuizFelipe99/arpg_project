using ArpgBase.Core;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class PricedSlot : VBoxContainer
{
    private static readonly Color AffordableColor = new(1f, 0.83f, 0.4f);
    private static readonly Color ExpensiveColor = new(1f, 0.48f, 0.42f);

    private readonly ItemSlotButton _slotButton = new();
    private readonly Label _priceLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };

    public void Initialize(Vector2 size, float iconScale, Action<ItemInstance> activate, ItemTooltip tooltip)
    {
        _slotButton.Initialize(size, iconScale);
        _slotButton.PrimaryClicked += activate;
        _slotButton.Hovered += tooltip.Track;
        _priceLabel.AddThemeFontSizeOverride("font_size", 12);
        AddThemeConstantOverride("separation", 1);
        AddChild(_slotButton);
        AddChild(_priceLabel);
    }

    public void Display(ItemInstance? item, long price, long availableGold, GameCatalog catalog)
    {
        _slotButton.Display(item, catalog);
        _priceLabel.Text = item is null ? string.Empty : $"{price:N0}";
        _priceLabel.Modulate = price <= availableGold ? AffordableColor : ExpensiveColor;
    }
}
