using Godot;

namespace ArpgBase.Interface;

public partial class GameMenu : Control
{
    private static readonly Vector2 ButtonSize = new(320f, 40f);

    private readonly VBoxContainer _mainPage = new();
    private readonly SettingsPage _settingsPage = new();

    [Export] private PanelContainer _panel = null!;

    public event Action? CharacterSwitchRequested;
    public event Action? QuitRequested;

    public override void _Ready()
    {
        var header = new PanelHeader();
        header.Initialize("Menu", Hide);
        _mainPage.AddThemeConstantOverride("separation", 12);
        _mainPage.AddChild(header);
        _mainPage.AddChild(CreateButton("Continuar", Hide));
        _mainPage.AddChild(CreateButton("Configurações", ShowSettings));
        _mainPage.AddChild(CreateButton("Trocar personagem", () => CharacterSwitchRequested?.Invoke()));
        _mainPage.AddChild(CreateButton("Salvar e sair do jogo", () => QuitRequested?.Invoke()));
        _settingsPage.Initialize(ShowMainPage);
        _panel.AddChild(_mainPage);
        _panel.AddChild(_settingsPage);
        ShowMainPage();
        VisibilityChanged += ShowMainPage;
    }

    private static Button CreateButton(string text, Action press)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
        button.Pressed += press;
        return button;
    }

    private void ShowSettings()
    {
        _mainPage.Visible = false;
        _settingsPage.Visible = true;
    }

    private void ShowMainPage()
    {
        _mainPage.Visible = true;
        _settingsPage.Visible = false;
    }
}
