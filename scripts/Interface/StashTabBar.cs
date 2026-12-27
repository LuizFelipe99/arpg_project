using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class StashTabBar : HBoxContainer
{
    public const int CurrencyTabIndex = -1;

    private static string CurrencyTabTitle => Localize("Moedas");
    private const int ScrollStep = 160;

    private static readonly Color CurrencyTabColor = new(0.85f, 0.7f, 0.35f);

    private readonly HBoxContainer _tabRow = new();
    private readonly ScrollContainer _tabScroll = new()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
        HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever
    };

    private readonly MenuButton _listButton = new() { Text = "≡", FocusMode = FocusModeEnum.None };
    private readonly Button _buyButton = new() { Text = "+", FocusMode = FocusModeEnum.None };
    private readonly List<StashTabButton> _tabButtons = [];

    private AccountStash _stash = null!;

    public event Action<int>? TabSelected;
    public event Action<int>? EditRequested;
    public event Action<StashDragPayload, int>? PayloadDropped;
    public event Action? BuyRequested;

    public void Initialize(AccountStash stash)
    {
        _stash = stash;
        AddThemeConstantOverride("separation", 4);
        _tabRow.AddThemeConstantOverride("separation", 4);
        _tabScroll.AddChild(_tabRow);
        AddChild(CreateArrow("◀", -ScrollStep));
        AddChild(_tabScroll);
        AddChild(CreateArrow("▶", ScrollStep));
        _buyButton.CustomMinimumSize = new Vector2(30f, 28f);
        _buyButton.Pressed += () => BuyRequested?.Invoke();
        AddChild(_buyButton);
        _listButton.CustomMinimumSize = new Vector2(30f, 28f);
        _listButton.GetPopup().IdPressed += id => TabSelected?.Invoke((int)id - 1);
        AddChild(_listButton);
        AddTabButton(CurrencyTabIndex);
    }

    public void Display(int selectedTabIndex, IReadOnlySet<int> markedTabIndexes)
    {
        while (_tabButtons.Count - 1 < _stash.Tabs.Count)
        {
            AddTabButton(_tabButtons.Count - 1);
        }

        foreach (var tabButton in _tabButtons)
        {
            var isSelected = tabButton.TabIndex == selectedTabIndex;
            var isMarked = markedTabIndexes.Contains(tabButton.TabIndex);
            tabButton.Display(DescribeTitle(tabButton.TabIndex), DescribeColor(tabButton.TabIndex), isSelected, isMarked);
        }

        _buyButton.Disabled = !_stash.CanBuyTab;
        _buyButton.TooltipText = _stash.CanBuyTab
            ? Localize($"Comprar uma aba nova por {_stash.NextTabPrice:N0} de ouro")
            : Localize("Limite de abas atingido");
        RefreshList();
    }

    public void Reveal(int tabIndex)
    {
        var tabButton = _tabButtons.Find(candidate => candidate.TabIndex == tabIndex);
        if (tabButton is null)
        {
            return;
        }

        _tabScroll.EnsureControlVisible(tabButton);
    }

    private Button CreateArrow(string text, int scrollDelta)
    {
        var arrowButton = new Button
        {
            Text = text,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(26f, 28f)
        };
        arrowButton.Pressed += () => _tabScroll.ScrollHorizontal += scrollDelta;
        return arrowButton;
    }

    private void AddTabButton(int tabIndex)
    {
        var tabButton = new StashTabButton();
        tabButton.Initialize(tabIndex);
        tabButton.Selected += selectedIndex => TabSelected?.Invoke(selectedIndex);
        tabButton.EditRequested += editedIndex => EditRequested?.Invoke(editedIndex);
        tabButton.PayloadDropped += (payload, destinationIndex) => PayloadDropped?.Invoke(payload, destinationIndex);
        _tabButtons.Add(tabButton);
        _tabRow.AddChild(tabButton);
    }

    private void RefreshList()
    {
        var listMenu = _listButton.GetPopup();
        listMenu.Clear();
        listMenu.AddItem(CurrencyTabTitle, CurrencyTabIndex + 1);
        for (var tabIndex = 0; tabIndex < _stash.Tabs.Count; tabIndex++)
        {
            listMenu.AddItem(_stash.DescribeTab(tabIndex), tabIndex + 1);
        }
    }

    private string DescribeTitle(int tabIndex)
    {
        return tabIndex == CurrencyTabIndex ? CurrencyTabTitle : _stash.DescribeTab(tabIndex);
    }

    private Color DescribeColor(int tabIndex)
    {
        return tabIndex == CurrencyTabIndex ? CurrencyTabColor : Color.FromHtml(_stash.Tabs[tabIndex].ColorHex);
    }
}
