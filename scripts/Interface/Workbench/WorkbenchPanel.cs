using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class WorkbenchPanel : PanelContainer, IItemReceiver, ICurrencyReceiver
{
    private static string Title => Localize("Bancada de Forja");
    private const float NavigationWidth = 164f;
    private const float NavigationCardHeight = 58f;
    private const float NavigationIconSize = 32f;

    private static readonly Vector2 BodySize = new(738f, 580f);

    private static ItemCraftOptions EnhanceOptions => new(
        Localize("Clique: escolher o item para mudar os bônus"),
        Localize("Escolha uma essência."),
        Localize("Aqui você muda os bônus de um item.\n\nEscolha o item e depois a essência. Este quadro mostra o que sai, o que fica e o que pode entrar, antes de você confirmar."),
        [
            EssenceEffect.RerollAffixes, EssenceEffect.RerollValues, EssenceEffect.AnchorAffix,
            EssenceEffect.MutateAffix, EssenceEffect.AscendRarity, EssenceEffect.BindSet
        ],
        false);

    private static ItemCraftOptions SocketOptions => new(
        Localize("Clique: escolher o item para os encaixes"),
        Localize("Escolha uma essência ou uma gema."),
        Localize("Aqui você abre encaixes e coloca gemas no item.\n\nEscolha o item e depois a essência ou a gema. O bônus exato aparece neste quadro, antes de você confirmar."),
        [EssenceEffect.OpenSocket, EssenceEffect.SealSocket],
        true);

    private readonly List<WorkbenchSection> _sections = [];
    private readonly List<WorkbenchCard> _navigationCards = [];
    private readonly VBoxContainer _navigation = WorkbenchStyle.Arrange<VBoxContainer>(6);
    private readonly HBoxContainer _body = WorkbenchStyle.Arrange<HBoxContainer>(12);

    private WorkbenchSelection _selection = null!;
    private FrameRefresh _frameRefresh = null!;
    private WorkbenchSection _activeSection = null!;

    public event Action? ReservationsChanged;
    public event Action<ItemInstance>? ItemCrafted;

    public bool IsReceiving => Visible;
    public string InventoryHint => _activeSection.InventoryHint;
    public string CurrencyHint => Localize("Clique: usar na bancada");
    public bool RefusesLockedItems => _activeSection.RefusesLockedItems;

    public void Initialize(WorkbenchServices services)
    {
        _selection = new WorkbenchSelection(services.Character);
        _frameRefresh = new FrameRefresh(this, RefreshWhenVisible);
        BuildLayout();
        AddSections(services);
        _activeSection = _sections[0];
        ShowActiveSection();
        _selection.Changed += AnnounceReservations;
        services.Character.Changed += _frameRefresh.Request;
        services.Wallet.Changed += _frameRefresh.Request;
        VisibilityChanged += Reset;
    }

    public bool Reserves(ItemInstance item) => _activeSection.Reserves(item);

    public void Receive(ItemInstance item) => _activeSection.Receive(item);

    public void ReceiveCurrency(string currencyId, bool isMovingAll)
    {
        if (_activeSection.TryReceiveCurrency(currencyId))
        {
            return;
        }

        if (_sections.Find(section => section.TryReceiveCurrency(currencyId)) is { } matchingSection)
        {
            Open(matchingSection);
        }
    }

    private void BuildLayout()
    {
        var header = new PanelHeader();
        header.Initialize(Title, () => Visible = false);
        _navigation.CustomMinimumSize = new Vector2(NavigationWidth, 0f);
        _body.CustomMinimumSize = BodySize;
        _body.AddChild(_navigation);
        AddChild(WorkbenchStyle.Arrange<VBoxContainer>(10, header, _body));
    }

    private void AddSections(WorkbenchServices services)
    {
        var forgeSection = new ForgeSection();
        forgeSection.Initialize(services);
        AddSection(forgeSection, Localize("Forjar"), Localize("3 itens viram 1"), "res://assets/ui/workbench_forge.svg");

        var enhanceSection = new ItemCraftSection();
        enhanceSection.Initialize(services, _selection, EnhanceOptions);
        AddSection(enhanceSection, Localize("Aprimorar"), Localize("mudar os bônus"), "res://assets/essences/essence_chaos.png");

        var socketSection = new ItemCraftSection();
        socketSection.Initialize(services, _selection, SocketOptions);
        AddSection(socketSection, Localize("Encaixes"), Localize("abrir e engastar"), "res://assets/essences/essence_opening.png");

        var fusionSection = new GemFusionSection();
        fusionSection.Initialize(services);
        AddSection(fusionSection, Localize("Gemas"), Localize("3 viram 1 melhor"), "res://assets/gems/gem_ruby_4.png");
    }

    private void AddSection(WorkbenchSection section, string title, string caption, string iconPath)
    {
        section.RefreshRequested += _frameRefresh.Request;
        section.ReservationsChanged += AnnounceReservations;
        section.ItemCrafted += item => ItemCrafted?.Invoke(item);
        _sections.Add(section);
        _body.AddChild(section);

        var navigationCard = new WorkbenchCard();
        navigationCard.Initialize(NavigationCardHeight, NavigationIconSize);
        navigationCard.Display(title, caption, WorkbenchStyle.TextColor);
        navigationCard.DisplayIcons(GD.Load<Texture2D>(iconPath));
        navigationCard.Pressed += () => Open(section);
        _navigationCards.Add(navigationCard);
        _navigation.AddChild(navigationCard);
    }

    private void Open(WorkbenchSection section)
    {
        if (section == _activeSection)
        {
            return;
        }

        _activeSection = section;
        ShowActiveSection();
        AnnounceReservations();
    }

    private void ShowActiveSection()
    {
        for (var sectionIndex = 0; sectionIndex < _sections.Count; sectionIndex++)
        {
            var isActive = _sections[sectionIndex] == _activeSection;
            _sections[sectionIndex].Visible = isActive;
            _navigationCards[sectionIndex].DisplayState(isActive, true);
        }
    }

    private void AnnounceReservations()
    {
        ReservationsChanged?.Invoke();
        _frameRefresh.Request();
    }

    private void Reset()
    {
        foreach (var section in _sections)
        {
            section.Reset();
        }

        _selection.Clear();
        RefreshWhenVisible();
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        _selection.Synchronize();
        _activeSection.Refresh();
    }
}
