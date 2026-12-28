using ArpgBase.Core;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public partial class GameMenu : Control
{
    private static string ShortcutHelp =>
        Localize("I inventário  •  C personagem  •  K magias\nJ diário  •  M mundo  •  Tab área\nB bestiário  •  P sala  •  Enter chat");

    private static readonly Color ShortcutColor = new(1f, 1f, 1f, 0.65f);
    private static readonly Vector2 ButtonSize = new(320f, 40f);

    private readonly VBoxContainer _mainPage = new();
    private readonly SettingsPage _settingsPage = new();
    private readonly LootFilterPage _lootFilterPage = new();

    [Export] private PanelContainer _panel = null!;

    public event Action? CharacterSwitchRequested;
    public event Action? QuitRequested;

    public void Initialize(GameCatalog catalog)
    {
        var header = new PanelHeader();
        header.Initialize(Localize("Menu"), Hide);
        _mainPage.AddThemeConstantOverride("separation", 12);
        _mainPage.AddChild(header);
        _mainPage.AddChild(CreateButton(Localize("Continuar"), Hide));
        _mainPage.AddChild(CreateButton(Localize("Configurações"), () => ShowPage(_settingsPage)));
        _mainPage.AddChild(CreateButton(Localize("Filtro de loot"), () => ShowPage(_lootFilterPage)));
        _mainPage.AddChild(CreateButton(Localize("Trocar personagem"), () => CharacterSwitchRequested?.Invoke()));
        _mainPage.AddChild(CreateButton(Localize("Salvar e sair do jogo"), () => QuitRequested?.Invoke()));
        _mainPage.AddChild(CreateShortcutHelp());
        _settingsPage.Initialize(ShowMainPage);
        _settingsPage.LanguageApplicationRequested += () => CharacterSwitchRequested?.Invoke();
        _lootFilterPage.Initialize(catalog, ShowMainPage);
        _panel.AddChild(_mainPage);
        _panel.AddChild(_settingsPage);
        _panel.AddChild(_lootFilterPage);
        ShowMainPage();
        VisibilityChanged += ShowMainPage;
    }

    private static Label CreateShortcutHelp()
    {
        var label = new Label
        {
            Text = ShortcutHelp,
            Visible = !MobilePlatform.IsActive,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = ShortcutColor
        };
        label.AddThemeFontSizeOverride("font_size", 13);
        return label;
    }

    private static Button CreateButton(string text, Action press)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
        button.Pressed += press;
        return button;
    }

    private void ShowMainPage()
    {
        ShowPage(_mainPage);
    }

    private void ShowPage(Control visiblePage)
    {
        foreach (var page in new Control[] { _mainPage, _settingsPage, _lootFilterPage })
        {
            page.Visible = page == visiblePage;
        }
    }
}
