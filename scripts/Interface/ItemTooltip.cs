using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class ItemTooltip : HBoxContainer
{
    private const int MaximumCardCount = 3;
    private const float WindowDistance = 10f;
    private const float ScreenMargin = 8f;
    private const int LayerAboveWindows = 5;
    private const string PriceColorHex = "ffd466";

    private readonly List<TooltipCard> _cards = [];

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private ItemDescriber _describer = null!;
    private ItemSlotButton? _trackedSlot;
    private ItemInstance? _displayedItem;
    private ItemInstance? _linkedItem;
    private Control? _linkWindow;
    private Vector2 _linkPosition;
    private bool _showsRanges;

    private Vector2 FittedSize => Size * Scale;

    public bool IsComparisonEnabled { get; set; } = true;
    public Func<ItemInstance, string>? DescribePrice { get; set; }

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
        _describer = new ItemDescriber(catalog, character);
        ZIndex = LayerAboveWindows;
        for (var cardIndex = 0; cardIndex < MaximumCardCount; cardIndex++)
        {
            var card = new TooltipCard();
            _cards.Add(card);
            AddChild(card);
        }
    }

    public void Track(ItemSlotButton slot)
    {
        _trackedSlot = slot;
        _displayedItem = null;
    }

    public void TrackLink(ItemInstance? item, Control window)
    {
        _linkedItem = item;
        _linkWindow = window;
        _linkPosition = GetGlobalMousePosition();
        _displayedItem = null;
    }

    public override void _Process(double delta)
    {
        if (_linkedItem is { } linkedItem && _linkWindow is { } linkWindow)
        {
            Present(linkedItem, () => PlaceNearLink(linkWindow));
            return;
        }

        if (_trackedSlot is not { Item: { } item } slot || !slot.IsVisibleInTree() || !IsPointedAt(slot, item))
        {
            Visible = false;
            _displayedItem = null;
            return;
        }

        Present(item, () => PlaceBeside(slot));
    }

    private static bool IsPointedAt(ItemSlotButton slot, ItemInstance item)
    {
        return MobilePlatform.IsActive ? TouchInspection.IsInspecting(item.Id) : slot.IsHovered();
    }

    private void Present(ItemInstance item, Action place)
    {
        var showsRanges = Input.IsKeyPressed(Key.Alt);
        if (item != _displayedItem)
        {
            DisplayItem(item, showsRanges);
            return;
        }

        if (showsRanges != _showsRanges)
        {
            FillCards(item, showsRanges);
        }

        place();
    }

    private void DisplayItem(ItemInstance item, bool showsRanges)
    {
        _displayedItem = item;
        FillCards(item, showsRanges);
        Visible = true;
        Modulate = Colors.Transparent;
        ResetSize();
    }

    private void FillCards(ItemInstance item, bool showsRanges)
    {
        _showsRanges = showsRanges;
        var isEquipped = _character.Equipment.Values.Contains(item);
        var isComparable = IsComparisonEnabled && !isEquipped && !item.IsUnidentified && _character.CanUse(item);
        var replacedItems = isComparable ? _character.FindReplacedItems(item) : [];
        var difference = replacedItems.Count > 0
            ? _describer.DescribeDifference(item, replacedItems, _character.Class)
            : string.Empty;
        _cards[^1].Display(
            isEquipped ? Localize("EQUIPADO") : string.Empty,
            _describer.Describe(item, showsRanges) + difference + DescribeMarkedPrice(item),
            GetRarityColor(item));
        for (var cardIndex = 0; cardIndex < MaximumCardCount - 1; cardIndex++)
        {
            DisplayReplacedItem(_cards[cardIndex], replacedItems.ElementAtOrDefault(cardIndex), showsRanges);
        }
    }

    private string DescribeMarkedPrice(ItemInstance item)
    {
        var isPriced = DescribePrice is not null && _linkedItem is null && !_character.Equipment.Values.Contains(item);
        return isPriced ? $"\n\n[color=#{PriceColorHex}]{DescribePrice!(item)}[/color]" : string.Empty;
    }

    private void DisplayReplacedItem(TooltipCard card, ItemInstance? replacedItem, bool showsRanges)
    {
        card.Visible = replacedItem is not null;
        if (replacedItem is null)
        {
            return;
        }

        card.Display(Localize("EQUIPADO AGORA"), _describer.Describe(replacedItem, showsRanges), GetRarityColor(replacedItem));
    }

    private Color GetRarityColor(ItemInstance item)
    {
        return Color.FromHtml(_catalog.GetRarity(item.RarityId).ColorHex);
    }

    private static Control FindWindow(Control slot)
    {
        var ancestor = slot.GetParentControl();
        while (ancestor is not null and not PanelContainer)
        {
            ancestor = ancestor.GetParentControl();
        }

        return ancestor ?? slot;
    }

    private void FitScreen()
    {
        ResetSize();
        var availableHeight = GetViewportRect().Size.Y - ScreenMargin * 2f;
        Scale = Vector2.One * Mathf.Min(1f, availableHeight / Mathf.Max(1f, Size.Y));
    }

    private void PlaceNearLink(Control window)
    {
        FitScreen();
        GlobalPosition = FindLinkPosition(window.GetGlobalRect(), GetViewportRect().Size);
        Modulate = Colors.White;
    }

    private Vector2 FindLinkPosition(Rect2 windowArea, Vector2 screenSize)
    {
        var farthestPosition = (screenSize - FittedSize - Vector2.One * ScreenMargin).Max(Vector2.One * ScreenMargin);
        var alignedLeft = Mathf.Clamp(_linkPosition.X, ScreenMargin, farthestPosition.X);
        var positionAbove = windowArea.Position.Y - FittedSize.Y - WindowDistance;
        if (positionAbove >= ScreenMargin)
        {
            return new Vector2(alignedLeft, positionAbove);
        }

        var positionBelow = windowArea.End.Y + WindowDistance;
        if (positionBelow <= farthestPosition.Y)
        {
            return new Vector2(alignedLeft, positionBelow);
        }

        var positionRight = windowArea.End.X + WindowDistance;
        var horizontalPosition = positionRight <= farthestPosition.X
            ? positionRight
            : Mathf.Max(ScreenMargin, windowArea.Position.X - FittedSize.X - WindowDistance);
        return new Vector2(horizontalPosition, Mathf.Clamp(_linkPosition.Y, ScreenMargin, farthestPosition.Y));
    }

    private void PlaceBeside(ItemSlotButton slot)
    {
        FitScreen();
        var slotArea = slot.GetGlobalRect();
        var windowArea = FindWindow(slot).GetGlobalRect();
        var screenSize = GetViewportRect().Size;
        var leftPosition = windowArea.Position.X - FittedSize.X - WindowDistance;
        var horizontalPosition = leftPosition >= ScreenMargin ? leftPosition : windowArea.End.X + WindowDistance;
        var lowestPosition = Mathf.Max(ScreenMargin, screenSize.Y - FittedSize.Y - ScreenMargin);
        GlobalPosition = new Vector2(
            Mathf.Min(horizontalPosition, screenSize.X - FittedSize.X - ScreenMargin),
            Mathf.Clamp(slotArea.Position.Y, ScreenMargin, lowestPosition));
        Modulate = Colors.White;
    }
}
