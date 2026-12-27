using System.Net;
using System.Net.Sockets;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Online;
using ArpgBase.Rifts;
using Godot;

namespace ArpgBase.Interface;

public partial class RoomPanel : PanelContainer, IItemReceiver
{
    private const int OfferColumnCount = 4;
    private const float TextWidth = 430f;

    private static readonly Vector2 SlotSize = new(48f, 48f);
    private static readonly Color ConfirmedColor = new(0.5f, 0.9f, 0.55f);

    private readonly List<ItemSlotButton> _ownButtons = [];
    private readonly List<ItemSlotButton> _partnerButtons = [];
    private readonly VBoxContainer _entrance = CreateColumn();
    private readonly VBoxContainer _lobby = CreateColumn();
    private readonly VBoxContainer _tradeArea = CreateColumn();
    private readonly HFlowContainer _memberRow = new();
    private readonly LineEdit _addressField = new() { PlaceholderText = Localize("Endereço do amigo (ex.: 26.10.20.30)") };
    private readonly Label _addressLabel = CreateText(string.Empty);
    private readonly Label _statusLabel = CreateText(Localize("Abra uma sala ou entre na de um amigo para trocar itens."));
    private readonly Label _ownLabel = CreateText(string.Empty);
    private readonly Label _partnerLabel = CreateText(string.Empty);

    private Button _confirmButton = null!;
    private Button _groupButton = null!;
    private GameRoom _room = null!;
    private GameCatalog _catalog = null!;

    public event Action? ReservationsChanged;

    public bool IsReceiving => Visible && _room.Trading.Session is not null;
    public string InventoryHint => Localize("Clique: oferecer ou retirar da troca");

    public void Initialize(GameRoom room, GameCatalog catalog, ItemTooltip tooltip)
    {
        _room = room;
        _catalog = catalog;
        BuildContent(tooltip);
        room.Changed += Refresh;
        room.Notified += message => _statusLabel.Text = message;
        VisibilityChanged += Refresh;
        Refresh();
    }

    public bool Reserves(ItemInstance item) => _room.Trading.Session?.OwnOffer.Contains(item) == true;

    public void Receive(ItemInstance item)
    {
        _room.Trading.ToggleOffer(item);
    }

    private static VBoxContainer CreateColumn()
    {
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 10);
        return column;
    }

    private static Label CreateText(string text)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        label.AddThemeFontSizeOverride("font_size", 14);
        return label;
    }

    private static Button CreateButton(string text, Action press)
    {
        var button = new Button
        {
            Text = text,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0f, 36f)
        };
        button.Pressed += press;
        return button;
    }

    private static string DescribeAddresses()
    {
        var addresses = IP.GetLocalAddresses().Where(IsReachableAddress);
        return Localize($"Seus endereços: {string.Join("  •  ", addresses)}");
    }

    private static bool IsReachableAddress(string address)
    {
        return IPAddress.TryParse(address, out var parsedAddress)
            && parsedAddress.AddressFamily == AddressFamily.InterNetwork
            && !IPAddress.IsLoopback(parsedAddress);
    }

    private void BuildContent(ItemTooltip tooltip)
    {
        var header = new PanelHeader();
        header.Initialize(Localize("Sala de amigos"), () => Visible = false);
        _confirmButton = CreateButton(Localize("Confirmar troca"), _room.Trading.Confirm);
        _groupButton = CreateButton(string.Empty, _room.Expedition.RequestJoin);

        _entrance.AddChild(CreateButton(Localize("Abrir minha sala"), _room.Host));
        _entrance.AddChild(_addressField);
        _entrance.AddChild(CreateButton(Localize("Entrar na sala do amigo"), Join));

        var offers = new HBoxContainer();
        offers.AddThemeConstantOverride("separation", 18);
        offers.AddChild(CreateOffer(_ownLabel, _ownButtons, tooltip));
        offers.AddChild(CreateOffer(_partnerLabel, _partnerButtons, tooltip));
        _ownButtons.ForEach(slotButton => slotButton.PrimaryClicked += _room.Trading.ToggleOffer);
        _tradeArea.AddChild(offers);
        _tradeArea.AddChild(_confirmButton);
        _tradeArea.AddChild(CreateButton(Localize("Cancelar troca"), _room.Trading.Stop));

        _lobby.AddChild(_addressLabel);
        _lobby.AddChild(_groupButton);
        _lobby.AddChild(_memberRow);
        _lobby.AddChild(_tradeArea);
        _lobby.AddChild(CreateButton(Localize("Sair da sala"), _room.Leave));

        _statusLabel.CustomMinimumSize = new Vector2(TextWidth, 0f);
        _addressLabel.CustomMinimumSize = new Vector2(TextWidth, 0f);
        var content = CreateColumn();
        content.AddChild(header);
        content.AddChild(_statusLabel);
        content.AddChild(_entrance);
        content.AddChild(_lobby);
        AddChild(content);
    }

    private static VBoxContainer CreateOffer(Label titleLabel, List<ItemSlotButton> slotButtons, ItemTooltip tooltip)
    {
        var grid = new GridContainer { Columns = OfferColumnCount };
        for (var slotIndex = 0; slotIndex < TradeSession.MaximumOfferSize; slotIndex++)
        {
            var slotButton = new ItemSlotButton();
            slotButton.Initialize(SlotSize);
            slotButton.Hovered += tooltip.Track;
            slotButtons.Add(slotButton);
            grid.AddChild(slotButton);
        }

        var offer = CreateColumn();
        offer.AddChild(titleLabel);
        offer.AddChild(grid);
        return offer;
    }

    private void Join()
    {
        _addressField.ReleaseFocus();
        _room.Join(_addressField.Text.Trim());
    }

    private void Refresh()
    {
        if (!Visible)
        {
            _addressField.ReleaseFocus();
            ReservationsChanged?.Invoke();
            return;
        }

        _entrance.Visible = !_room.IsOpen;
        _lobby.Visible = _room.IsOpen;
        _addressLabel.Visible = _room.IsHost;
        _addressLabel.Text = _room.IsHost ? DescribeAddresses() : string.Empty;
        RefreshGroupButton();
        RefreshMembers();
        RefreshTrade();
        CallDeferred(Control.MethodName.ResetSize);
        ReservationsChanged?.Invoke();
    }

    private void RefreshGroupButton()
    {
        _groupButton.Visible = _room.Expedition.CanJoin;
        if (_room.Expedition.Current is not { } expedition)
        {
            return;
        }

        if (expedition.Rift is { } bossTicket && RiftZones.IsBossArena(expedition.ZoneId))
        {
            _groupButton.Text = Localize($"Ir até o grupo: {RiftTexts.DescribeBossFight(bossTicket)}");
            return;
        }

        if (expedition.Rift is { } rift)
        {
            _groupButton.Text = Localize($"Ir até o grupo: Fenda nível {rift.Level}");
            return;
        }

        var zoneName = _catalog.FindZone(expedition.ZoneId)?.Name ?? Localize("mapa");
        var difficultyName = _catalog.GetDifficultyOrDefault(expedition.DifficultyId).Name;
        _groupButton.Text = Localize($"Ir até o grupo: {zoneName} ({difficultyName})");
    }

    private void RefreshMembers()
    {
        foreach (var memberButton in _memberRow.GetChildren())
        {
            _memberRow.RemoveChild(memberButton);
            memberButton.QueueFree();
        }

        foreach (var (memberId, memberName) in _room.MemberNames)
        {
            var memberButton = CreateButton(Localize($"Trocar com {memberName}"), () => _room.Trading.Start(memberId));
            memberButton.Disabled = _room.Trading.Session?.PartnerId == memberId;
            _memberRow.AddChild(memberButton);
        }
    }

    private void RefreshTrade()
    {
        _tradeArea.Visible = _room.Trading.Session is not null;
        if (_room.Trading.Session is not { } session)
        {
            return;
        }

        DisplayOffer(_ownButtons, session.OwnOffer);
        DisplayOffer(_partnerButtons, session.PartnerOffer);
        DisplayConfirmation(_ownLabel, Localize("Você dá"), session.IsOwnConfirmed);
        DisplayConfirmation(_partnerLabel, Localize("Você recebe"), session.IsPartnerConfirmed);
        _confirmButton.Disabled = !session.CanConfirm;
    }

    private void DisplayOffer(List<ItemSlotButton> slotButtons, IReadOnlyList<ItemInstance> items)
    {
        for (var slotIndex = 0; slotIndex < slotButtons.Count; slotIndex++)
        {
            slotButtons[slotIndex].Display(items.ElementAtOrDefault(slotIndex), _catalog);
        }
    }

    private static void DisplayConfirmation(Label label, string title, bool isConfirmed)
    {
        label.Text = isConfirmed ? Localize($"{title} (confirmado)") : title;
        label.Modulate = isConfirmed ? ConfirmedColor : Colors.White;
    }
}
