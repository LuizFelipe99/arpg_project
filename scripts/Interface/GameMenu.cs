using ArpgBase.Core;
using Godot;

namespace ArpgBase.Interface;

public partial class GameMenu : Control
{
    private static readonly Vector2 ButtonSize = new(320f, 40f);

    private readonly Label _volumeLabel = new();

    [Export] private PanelContainer _panel = null!;

    public event Action? CharacterSwitchRequested;
    public event Action? QuitRequested;

    public override void _Ready()
    {
        var header = new PanelHeader();
        header.Initialize("Menu", Hide);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 12);
        content.AddChild(header);
        content.AddChild(CreateButton("Continuar", Hide));
        content.AddChild(_volumeLabel);
        content.AddChild(CreateVolumeSlider());
        content.AddChild(CreateFullscreenToggle());
        content.AddChild(CreateButton("Trocar personagem", () => CharacterSwitchRequested?.Invoke()));
        content.AddChild(CreateButton("Salvar e sair do jogo", () => QuitRequested?.Invoke()));
        _panel.AddChild(content);
        ShowVolume();
    }

    private static Button CreateButton(string text, Action press)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
        button.Pressed += press;
        return button;
    }

    private static CheckButton CreateFullscreenToggle()
    {
        var toggle = new CheckButton
        {
            Text = "Tela cheia",
            ButtonPressed = GameSettings.IsFullscreen,
            FocusMode = FocusModeEnum.None
        };
        toggle.Toggled += GameSettings.ChangeWindowMode;
        return toggle;
    }

    private HSlider CreateVolumeSlider()
    {
        var slider = new HSlider
        {
            MaxValue = 1d,
            Step = 0.05d,
            Value = GameSettings.Volume,
            Scrollable = false,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0f, 24f)
        };
        slider.ValueChanged += volume =>
        {
            GameSettings.ChangeVolume((float)volume);
            ShowVolume();
        };
        slider.DragEnded += _ => GameSettings.Save();
        return slider;
    }

    private void ShowVolume()
    {
        _volumeLabel.Text = $"Volume  {GameSettings.Volume * 100f:0}%";
    }
}
