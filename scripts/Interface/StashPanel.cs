using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class StashPanel : PanelContainer, IItemReceiver
{
    private const int ColumnCount = 8;
    private const string FailureStatus = "Não foi possível salvar o baú. O item ficou onde estava.";

    private static readonly Vector2 SlotSize = new(48f, 48f);

    private readonly List<ItemSlotButton> _slotButtons = [];
    private readonly Label _statusLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private AccountStash _stash = null!;

    public event Action? ReservationsChanged;

    public bool IsReceiving => Visible;
    public string InventoryHint => "Clique: guardar no baú";

    public void Initialize(Character character, GameCatalog catalog, AccountStash stash, ItemTooltip tooltip)
    {
        _character = character;
        _catalog = catalog;
        _stash = stash;
        BuildContent(tooltip);
        stash.Changed += Refresh;
        VisibilityChanged += HandleVisibility;
    }

    public bool Reserves(ItemInstance item) => false;

    public void Receive(ItemInstance item)
    {
        ShowResult(_stash.Deposit(item, _character), "O baú está cheio.");
    }

    private void BuildContent(ItemTooltip tooltip)
    {
        var header = new PanelHeader();
        header.Initialize("Baú compartilhado", () => Visible = false);
        var sortButton = new Button { Text = "Organizar", FocusMode = FocusModeEnum.None };
        sortButton.Pressed += _stash.Sort;
        _statusLabel.AddThemeFontSizeOverride("font_size", 13);

        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        content.AddChild(header);
        content.AddChild(CreateSlots(tooltip));
        content.AddChild(_statusLabel);
        content.AddChild(sortButton);
        AddChild(content);
    }

    private ScrollContainer CreateSlots(ItemTooltip tooltip)
    {
        var grid = new GridContainer { Columns = ColumnCount };
        for (var slotIndex = 0; slotIndex < AccountStash.Capacity; slotIndex++)
        {
            var slotButton = new ItemSlotButton();
            slotButton.Initialize(SlotSize, 2f);
            slotButton.PrimaryClicked += Withdraw;
            slotButton.Hovered += tooltip.Track;
            _slotButtons.Add(slotButton);
            grid.AddChild(slotButton);
        }

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        scroll.AddChild(grid);
        return scroll;
    }

    private void HandleVisibility()
    {
        if (Visible)
        {
            _stash.Reload();
        }

        ReservationsChanged?.Invoke();
    }

    private void Withdraw(ItemInstance item)
    {
        ShowResult(_stash.Withdraw(item, _character), "Sua mochila está cheia.");
    }

    private void ShowResult(StashTransferResult result, string fullStatus)
    {
        if (result == StashTransferResult.Completed)
        {
            return;
        }

        _statusLabel.Text = result == StashTransferResult.DestinationFull ? fullStatus : FailureStatus;
    }

    private void Refresh()
    {
        for (var slotIndex = 0; slotIndex < _slotButtons.Count; slotIndex++)
        {
            _slotButtons[slotIndex].Display(_stash.Items.ElementAtOrDefault(slotIndex), _catalog);
        }

        _statusLabel.Text = $"Só você vê. Vale para todos os seus personagens.   {_stash.Items.Count}/{AccountStash.Capacity}";
    }
}
