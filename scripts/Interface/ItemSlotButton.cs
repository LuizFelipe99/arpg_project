using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public enum ItemSearchState
{
    Neutral,
    Match,
    Miss
}

public partial class ItemSlotButton : Button
{
    private const string NormalTexturePath = "res://assets/ui/slot.png";
    private const string HoverTexturePath = "res://assets/ui/slot_hover.png";
    private const float TextureMargin = 6f;
    private const float IconFillRatio = 0.84f;
    private const float GlowSeconds = 0.25f;
    private const float GlowFillOpacity = 0.22f;
    private const float GlowBorderOpacity = 0.55f;
    private const float UnidentifiedMarkRatio = 0.6f;
    private const string UnidentifiedMark = "?";
    private const float ShakeStepSeconds = 0.04f;

    private static readonly Color EmptyTint = new(0.36f, 0.34f, 0.46f);
    private static readonly Color GhostTint = new(0f, 0f, 0f, 0.42f);
    private static readonly Color OccupiedTint = new(1f, 1f, 1f, 0.32f);
    private static readonly Color ReservedTint = new(0.45f, 0.45f, 0.5f, 0.55f);
    private static readonly Color UnidentifiedTint = new(0.42f, 0.38f, 0.55f);
    private static readonly Color UnidentifiedMarkColor = new(1f, 0.9f, 0.55f);
    private static readonly Color ReservedBorderColor = new(0.35f, 0.95f, 0.95f);
    private static readonly Color SearchMatchColor = new(1f, 0.82f, 0.3f);
    private static readonly Color EmptySocketColor = new(0.85f, 0.82f, 0.95f, 0.85f);
    private static readonly Color SocketShadowColor = new(0f, 0f, 0f, 0.75f);
    private static readonly Color LockColor = new(1f, 0.85f, 0.4f);
    private static readonly Color LockShadowColor = new(0f, 0f, 0f, 0.75f);
    private static readonly Color SearchMissShade = new(0f, 0f, 0f, 0.55f);
    private static readonly float[] ShakeOffsets = [3f, -3f, 2f, -2f, 1f, 0f];

    private Texture2D? _ghostIcon;
    private Texture2D? _itemIcon;
    private Texture2D? _occupyingIcon;
    private bool _isReserved;
    private ItemSearchState _searchState;
    private bool _isLocked;
    private List<Color?> _socketColors = [];
    private ItemInstance? _concealedItem;
    private Color _glowColor;
    private float _glowStrength;
    private Tween? _glowTween;
    private Tween? _shakeTween;
    private Vector2 _restingPosition;

    public event Action<ItemInstance>? PrimaryClicked;
    public event Action<ItemInstance>? SecondaryClicked;
    public event Action<ItemInstance>? QuickMoveClicked;
    public event Action<ItemInstance>? DiscardClicked;
    public event Action<ItemInstance>? LockToggleClicked;
    public event Action<ItemInstance>? LinkClicked;
    public event Action<ItemSlotButton>? Hovered;

    public ItemInstance? Item { get; private set; }
    public Texture2D? ItemIcon => _itemIcon;

    private bool IsItemConcealed => _concealedItem is not null && _concealedItem == Item;

    public void Initialize(Vector2 size, string? ghostIconPath = null)
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _ghostIcon = ghostIconPath is null ? null : GD.Load<Texture2D>(ghostIconPath);
        CustomMinimumSize = size;
        Size = size;
        FocusMode = FocusModeEnum.None;
        MouseEntered += () => Hovered?.Invoke(this);
        if (MobilePlatform.IsActive)
        {
            new ItemTouchGestures().Initialize(this);
        }
        else
        {
            GuiInput += HandleGuiInput;
        }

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
        _socketColors = DescribeSockets(item, catalog);
        if (item is null)
        {
            _itemIcon = null;
            ApplyTint(EmptyTint);
            return;
        }

        _itemIcon = GD.Load<Texture2D>(catalog.GetItem(item.DefinitionId).IconPath);
        ApplyTint(Color.FromHtml(catalog.GetRarity(item.RarityId).ColorHex));
    }

    public void DisplayLock(bool isLocked)
    {
        if (isLocked == _isLocked)
        {
            return;
        }

        _isLocked = isLocked;
        QueueRedraw();
    }

    public void DisplaySearchState(ItemSearchState searchState)
    {
        if (searchState == _searchState)
        {
            return;
        }

        _searchState = searchState;
        QueueRedraw();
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

    public virtual void Activate()
    {
        if (Item is not null)
        {
            PrimaryClicked?.Invoke(Item);
        }
    }

    public List<TouchChoice> ListTouchChoices()
    {
        if (Item is not { } item)
        {
            return [];
        }

        (string Title, Action<ItemInstance>? Handler)[] choices =
        [
            (Localize("Equipar ou identificar"), SecondaryClicked),
            (Localize("Mostrar no chat"), LinkClicked),
            (Localize("Travar ou destravar"), LockToggleClicked),
            (Localize("Jogar no chão"), DiscardClicked)
        ];
        return choices
            .Where(choice => choice.Handler is not null)
            .Select(choice => new TouchChoice(choice.Title, () => choice.Handler!(item)))
            .ToList();
    }

    public Rect2 GetGlobalIconRect()
    {
        var iconRect = CalculateIconRect();
        return iconRect with { Position = GlobalPosition + iconRect.Position };
    }

    public void Conceal(ItemInstance item)
    {
        _concealedItem = item;
        QueueRedraw();
    }

    public void Reveal(ItemInstance item)
    {
        if (_concealedItem != item)
        {
            return;
        }

        _concealedItem = null;
        QueueRedraw();
    }

    public void Glow(Color color)
    {
        _glowColor = color;
        _glowTween?.Kill();
        _glowTween = CreateTween();
        _glowTween.TweenMethod(Callable.From<float>(ShowGlow), 1f, 0f, GlowSeconds)
            .SetEase(Tween.EaseType.In)
            .SetTrans(Tween.TransitionType.Sine);
    }

    public void Shake()
    {
        StopShaking();
        _restingPosition = Position;
        _shakeTween = CreateTween();
        foreach (var shakeOffset in ShakeOffsets)
        {
            _shakeTween.TweenProperty(this, "position:x", _restingPosition.X + shakeOffset, ShakeStepSeconds);
        }

        _shakeTween.TweenCallback(Callable.From(StopShaking));
    }

    public override void _Draw()
    {
        DrawGlowFill();
        DrawContent();
        DrawGlowBorder();
        DrawSearchState();
        DrawLock();
        DrawSockets();
        if (!_isReserved)
        {
            return;
        }

        DrawRect(new Rect2(Vector2.Zero, Size).Grow(-3f), ReservedBorderColor, false, 2f);
    }

    private void DrawContent()
    {
        if (_itemIcon is not null && !IsItemConcealed)
        {
            DrawIcon(_itemIcon, ChooseIconTint());
            DrawUnidentifiedMark();
            return;
        }

        if (_occupyingIcon is not null)
        {
            DrawIcon(_occupyingIcon, OccupiedTint);
            return;
        }

        if (_ghostIcon is null)
        {
            return;
        }

        DrawIcon(_ghostIcon, GhostTint);
    }

    private Color ChooseIconTint()
    {
        if (_isReserved)
        {
            return ReservedTint;
        }

        return Item?.IsUnidentified == true ? UnidentifiedTint : Colors.White;
    }

    private void DrawUnidentifiedMark()
    {
        if (Item?.IsUnidentified != true)
        {
            return;
        }

        var font = GetThemeDefaultFont();
        var fontSize = Mathf.RoundToInt(Mathf.Min(Size.X, Size.Y) * UnidentifiedMarkRatio);
        var markSize = font.GetStringSize(UnidentifiedMark, fontSize: fontSize);
        var baseline = new Vector2(
            (Size.X - markSize.X) / 2f, (Size.Y - markSize.Y) / 2f + font.GetAscent(fontSize));
        DrawStringOutline(font, baseline, UnidentifiedMark, fontSize: fontSize, size: 6, modulate: Colors.Black);
        DrawString(font, baseline, UnidentifiedMark, fontSize: fontSize, modulate: UnidentifiedMarkColor);
    }

    private static List<Color?> DescribeSockets(ItemInstance? item, GameCatalog catalog)
    {
        if (item is null)
        {
            return [];
        }

        var gemColors = item.SocketedGems
            .Select(gem => catalog.FindGem(gem.GemId) is { } definition ? Color.FromHtml(definition.ColorHex) : (Color?)Colors.White);
        return gemColors.Concat(Enumerable.Repeat<Color?>(null, item.FreeSocketCount)).ToList();
    }

    private void DrawSockets()
    {
        if (Item is null || IsItemConcealed)
        {
            return;
        }

        for (var socketIndex = 0; socketIndex < _socketColors.Count; socketIndex++)
        {
            var center = new Vector2(8f + socketIndex * 9f, Size.Y - 8f);
            DrawCircle(center, 4.5f, SocketShadowColor, antialiased: true);
            if (_socketColors[socketIndex] is { } gemColor)
            {
                DrawCircle(center, 3.2f, gemColor, antialiased: true);
                continue;
            }

            DrawArc(center, 3f, 0f, Mathf.Tau, 12, EmptySocketColor, 1.2f, true);
        }
    }

    private void DrawLock()
    {
        if (!_isLocked || Item is null)
        {
            return;
        }

        var bodyRect = new Rect2(Size.X - 15f, 6f, 10f, 8f);
        DrawRect(bodyRect.Grow(1f), LockShadowColor);
        DrawArc(new Vector2(bodyRect.GetCenter().X, bodyRect.Position.Y), 3.5f, Mathf.Pi, Mathf.Tau, 8, LockShadowColor, 3f, true);
        DrawArc(new Vector2(bodyRect.GetCenter().X, bodyRect.Position.Y), 3.5f, Mathf.Pi, Mathf.Tau, 8, LockColor, 1.5f, true);
        DrawRect(bodyRect, LockColor);
    }

    private void DrawSearchState()
    {
        var slotArea = new Rect2(Vector2.Zero, Size).Grow(-TextureMargin / 2f);
        switch (_searchState)
        {
            case ItemSearchState.Match when Item is not null:
                DrawRect(slotArea, SearchMatchColor, false, 2f);
                return;
            case ItemSearchState.Miss:
                DrawRect(slotArea, SearchMissShade);
                return;
        }
    }

    private void DrawGlowFill()
    {
        if (_glowStrength <= 0f)
        {
            return;
        }

        DrawRect(GlowArea(), _glowColor with { A = GlowFillOpacity * _glowStrength });
    }

    private void DrawGlowBorder()
    {
        if (_glowStrength <= 0f)
        {
            return;
        }

        DrawRect(GlowArea(), _glowColor with { A = GlowBorderOpacity * _glowStrength }, false, 2f);
    }

    private Rect2 GlowArea() => new Rect2(Vector2.Zero, Size).Grow(-TextureMargin / 2f);

    private void ShowGlow(float strength)
    {
        _glowStrength = strength;
        QueueRedraw();
    }

    private void StopShaking()
    {
        if (_shakeTween is null)
        {
            return;
        }

        _shakeTween.Kill();
        _shakeTween = null;
        Position = _restingPosition;
    }

    private void DrawIcon(Texture2D icon, Color tint)
    {
        DrawTextureRect(icon, CalculateIconRect(), false, tint);
    }

    private Rect2 CalculateIconRect()
    {
        var iconSize = Vector2.One * Mathf.Round(Mathf.Min(Size.X, Size.Y) * IconFillRatio);
        return new Rect2(((Size - iconSize) / 2f).Round(), iconSize);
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
                RaiseClick(SelectModifiedLeftClick(mouseButton), PrimaryClicked, Item);
                return;
            case MouseButton.Right:
                RaiseClick(SelectModifiedRightClick(mouseButton), SecondaryClicked, Item);
                return;
        }
    }

    private Action<ItemInstance>? SelectModifiedLeftClick(InputEventMouseButton mouseButton)
    {
        if (mouseButton.CtrlPressed)
        {
            return QuickMoveClicked;
        }

        return mouseButton.ShiftPressed ? LinkClicked : null;
    }

    private Action<ItemInstance>? SelectModifiedRightClick(InputEventMouseButton mouseButton)
    {
        if (mouseButton.CtrlPressed)
        {
            return DiscardClicked;
        }

        return mouseButton.ShiftPressed ? LockToggleClicked : null;
    }

    private static void RaiseClick(
        Action<ItemInstance>? modifiedHandler,
        Action<ItemInstance>? plainHandler,
        ItemInstance item)
    {
        var handler = modifiedHandler ?? plainHandler;
        handler?.Invoke(item);
    }
}
