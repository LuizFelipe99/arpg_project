using ArpgBase.Core;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class ItemSlotButton : Button
{
    private const string NormalTexturePath = "res://assets/ui/slot.png";
    private const string HoverTexturePath = "res://assets/ui/slot_hover.png";
    private const float TextureMargin = 6f;
    private const float IconFillRatio = 0.84f;

    private static readonly Color EmptyTint = new(0.36f, 0.34f, 0.46f);
    private static readonly Color GhostTint = new(0f, 0f, 0f, 0.42f);
    private static readonly Color OccupiedTint = new(1f, 1f, 1f, 0.32f);
    private static readonly Color ReservedTint = new(0.45f, 0.45f, 0.5f, 0.55f);
    private static readonly Color ReservedBorderColor = new(0.35f, 0.95f, 0.95f);

    private Texture2D? _ghostIcon;
    private Texture2D? _itemIcon;
    private Texture2D? _occupyingIcon;
    private bool _isReserved;

    public event Action<ItemInstance>? PrimaryClicked;
    public event Action<ItemInstance>? SecondaryClicked;
    public event Action<ItemSlotButton>? Hovered;

    public ItemInstance? Item { get; private set; }

    public void Initialize(Vector2 size, string? ghostIconPath = null)
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _ghostIcon = ghostIconPath is null ? null : GD.Load<Texture2D>(ghostIconPath);
        CustomMinimumSize = size;
        Size = size;
        FocusMode = FocusModeEnum.None;
        MouseEntered += () => Hovered?.Invoke(this);
        GuiInput += HandleGuiInput;
        ApplyTint(EmptyTint);
    }

    public void Display(ItemInstance? item, GameCatalog catalog, bool isReserved = false)
    {
        _isReserved = isReserved;
        _occupyingIcon = null;
        QueueRedraw();
        if (item == Item)
        {
            return;
        }

        Item = item;
        if (item is null)
        {
            _itemIcon = null;
            ApplyTint(EmptyTint);
            return;
        }

        _itemIcon = GD.Load<Texture2D>(catalog.GetItem(item.DefinitionId).IconPath);
        ApplyTint(Color.FromHtml(catalog.GetRarity(item.RarityId).ColorHex));
    }

    public void DisplayOccupiedBy(ItemDefinition twoHandedWeapon)
    {
        _occupyingIcon = GD.Load<Texture2D>(twoHandedWeapon.IconPath);
        QueueRedraw();
    }

    public void DisplayExpectedRarity(RarityDefinition? rarity)
    {
        ApplyTint(rarity is null ? EmptyTint : Color.FromHtml(rarity.ColorHex).Darkened(0.35f));
    }

    public override void _Draw()
    {
        if (_itemIcon is not null)
        {
            DrawIcon(_itemIcon, _isReserved ? ReservedTint : Colors.White);
        }
        else if (_occupyingIcon is not null)
        {
            DrawIcon(_occupyingIcon, OccupiedTint);
        }
        else if (_ghostIcon is not null)
        {
            DrawIcon(_ghostIcon, GhostTint);
        }

        if (!_isReserved)
        {
            return;
        }

        DrawRect(new Rect2(Vector2.Zero, Size).Grow(-3f), ReservedBorderColor, false, 2f);
    }

    private void DrawIcon(Texture2D icon, Color tint)
    {
        var iconSize = Vector2.One * Mathf.Round(Mathf.Min(Size.X, Size.Y) * IconFillRatio);
        DrawTextureRect(icon, new Rect2(((Size - iconSize) / 2f).Round(), iconSize), false, tint);
    }

    private void ApplyTint(Color tint)
    {
        AddThemeStyleboxOverride("normal", CreateStyle(NormalTexturePath, tint));
        AddThemeStyleboxOverride("hover", CreateStyle(HoverTexturePath, tint));
        AddThemeStyleboxOverride("pressed", CreateStyle(HoverTexturePath, tint));
    }

    private static StyleBoxTexture CreateStyle(string texturePath, Color tint)
    {
        var style = new StyleBoxTexture { Texture = GD.Load<Texture2D>(texturePath), ModulateColor = tint };
        style.SetTextureMarginAll(TextureMargin);
        return style;
    }

    private void HandleGuiInput(InputEvent inputEvent)
    {
        if (Item is null || inputEvent is not InputEventMouseButton { Pressed: true } mouseButton)
        {
            return;
        }

        switch (mouseButton.ButtonIndex)
        {
            case MouseButton.Left:
                PrimaryClicked?.Invoke(Item);
                return;
            case MouseButton.Right:
                SecondaryClicked?.Invoke(Item);
                return;
        }
    }
}
