using ArpgBase.Actions;
using ArpgBase.Contracts;
using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class HunterPanel : PanelContainer
{
    private const int FontSize = 14;
    private const float TextWidth = 400f;

    private static readonly Color MarksColor = new(0.95f, 0.8f, 0.45f);
    private static readonly Color HintColor = InterfacePalette.Muted;
    private static readonly Color DoneColor = new(0.55f, 0.85f, 0.5f);
    private static readonly Color WarningColor = new(1f, 0.48f, 0.42f);

    private readonly Label _marksLabel = CreateText();
    private readonly Label _resetLabel = CreateText();
    private readonly VBoxContainer _contractList = new();
    private readonly VBoxContainer _offerList = new();
    private readonly OptionButton _slotPicker = new() { FocusMode = FocusModeEnum.None };
    private readonly OptionButton _bossPicker = new() { FocusMode = FocusModeEnum.None };
    private readonly Label _statusLabel = CreateText();
    private readonly Dictionary<HunterOffer, Button> _offerButtons = [];

    private ContractTracker _tracker = null!;
    private HunterShop _shop = null!;
    private IActionRunner _actions = null!;
    private AccountWallet _wallet = null!;
    private GameCatalog _catalog = null!;

    public void Initialize(ContractTracker tracker, HunterShop shop, AccountWallet wallet, GameCatalog catalog, IActionRunner actions)
    {
        _actions = actions;
        _tracker = tracker;
        _shop = shop;
        _wallet = wallet;
        _catalog = catalog;
        CustomMinimumSize = new Vector2(440f, 0f);
        BuildContent();
        var frameRefresh = new FrameRefresh(this, RefreshWhenVisible);
        tracker.Changed += frameRefresh.Request;
        wallet.Changed += frameRefresh.Request;
        VisibilityChanged += RefreshWhenVisible;
    }

    private void BuildContent()
    {
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 8);
        var header = new PanelHeader();
        header.Initialize(Localize("Caçadora"), Hide);
        content.AddChild(header);
        _marksLabel.Modulate = MarksColor;
        _marksLabel.AddThemeFontSizeOverride("font_size", 18);
        content.AddChild(_marksLabel);
        content.AddChild(CreateSectionTitle(Localize("Contratos da semana")));
        _resetLabel.Modulate = HintColor;
        content.AddChild(_resetLabel);
        _contractList.AddThemeConstantOverride("separation", 4);
        content.AddChild(_contractList);
        content.AddChild(CreateSectionTitle(Localize("Trocar Marcas do Caçador")));
        _offerList.AddThemeConstantOverride("separation", 4);
        content.AddChild(_offerList);
        _statusLabel.Modulate = HintColor;
        content.AddChild(_statusLabel);
        AddChild(content);
        BuildOffers();
    }

    private void BuildOffers()
    {
        foreach (var slot in Enum.GetValues<EquipmentSlot>())
        {
            _slotPicker.AddItem(SlotNames.DescribeSingular(slot), (int)slot);
        }

        foreach (var boss in _catalog.RiftBosses)
        {
            _bossPicker.AddItem(_catalog.GetEnemy(boss.EnemyId).Name.Split(',')[0]);
            _bossPicker.SetItemMetadata(_bossPicker.ItemCount - 1, boss.Id);
        }

        foreach (var offer in _catalog.Contracts.Offers)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 8);
            var nameLabel = CreateText(HorizontalAlignment.Left);
            nameLabel.CustomMinimumSize = new Vector2(offer.Kind == HunterOfferKind.Essence ? 250f : 150f, 0f);
            nameLabel.Text = _shop.DescribeOffer(offer);
            row.AddChild(nameLabel);
            if (FindPicker(offer.Kind) is { } picker)
            {
                picker.CustomMinimumSize = new Vector2(100f, 0f);
                row.AddChild(picker);
            }

            var buyButton = new Button
            {
                Text = Localize($"{offer.Price} Marcas"),
                FocusMode = FocusModeEnum.None,
                CustomMinimumSize = new Vector2(110f, 30f)
            };
            buyButton.Pressed += () => Buy(offer);
            _offerButtons[offer] = buyButton;
            row.AddChild(buyButton);
            _offerList.AddChild(row);
        }
    }

    private OptionButton? FindPicker(HunterOfferKind kind)
    {
        return kind switch
        {
            HunterOfferKind.Crate => _slotPicker,
            HunterOfferKind.TormentKey => _bossPicker,
            _ => null
        };
    }

    private async void Buy(HunterOffer offer)
    {
        if (_actions.IsBusy)
        {
            return;
        }

        if (_shop.FindRejection(offer) is { } rejection)
        {
            ShowStatus(rejection, WarningColor);
            return;
        }

        var outcome = await _actions.RunAsync(new BuyHunterOffer(
            offer.Id,
            (EquipmentSlot)_slotPicker.GetSelectedId(),
            _bossPicker.GetItemMetadata(_bossPicker.Selected).AsString()));
        if (!outcome.IsCompleted)
        {
            ShowStatus(outcome.FailureReason, WarningColor);
            return;
        }

        if (outcome.Item is not { } item)
        {
            ShowStatus(Localize($"Troca feita: {_shop.DescribeOffer(offer)}"), DoneColor);
            return;
        }

        var itemName = _catalog.GetItem(item.DefinitionId).Name;
        ShowStatus(Localize($"Troca feita: {itemName} ({_catalog.GetRarity(item.RarityId).Name}) foi para a mochila"), DoneColor);
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        _marksLabel.Text = Localize($"Marcas do Caçador: {_wallet.HunterMarks:N0}");
        var timeLeft = ContractWeek.FindTimeUntilNextWeek(DateTime.UtcNow);
        _resetLabel.Text = Localize($"Novos contratos em {timeLeft.Days}d {timeLeft.Hours}h. O progresso é de cada personagem.");
        RefreshContracts();
        foreach (var (offer, button) in _offerButtons)
        {
            button.Disabled = _shop.FindRejection(offer) is not null;
            button.TooltipText = _shop.FindRejection(offer) ?? string.Empty;
        }
    }

    private void RefreshContracts()
    {
        foreach (var child in _contractList.GetChildren())
        {
            _contractList.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var contract in _tracker.Contracts)
        {
            var progress = _tracker.Progress;
            var isComplete = progress.IsComplete(contract);
            var line = CreateText(HorizontalAlignment.Left);
            line.Modulate = isComplete ? DoneColor : Colors.White;
            line.Text = isComplete
                ? Localize($"✓ {contract.Description}  (+{contract.Marks} Marcas recebidas)")
                : Localize($"• {contract.Description}  {progress.GetProgress(contract)}/{contract.RequiredProgress}  (+{contract.Marks} Marcas)");
            _contractList.AddChild(line);
        }
    }

    private void ShowStatus(string text, Color color)
    {
        _statusLabel.Text = text;
        _statusLabel.Modulate = color;
    }

    private static Label CreateSectionTitle(string text)
    {
        var label = CreateText();
        label.Text = text;
        label.AddThemeFontSizeOverride("font_size", 16);
        return label;
    }

    private static Label CreateText(HorizontalAlignment alignment = HorizontalAlignment.Center)
    {
        var label = new Label
        {
            HorizontalAlignment = alignment,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(TextWidth, 0f)
        };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        return label;
    }
}
