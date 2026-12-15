using ArpgBase.Core;
using Godot;

namespace ArpgBase.Interface;

public partial class SettingsPage : VBoxContainer
{
    private static readonly Vector2 ButtonSize = new(320f, 40f);

    private readonly Label _volumeLabel = new();
    private readonly Label _areaMapOpacityLabel = new();

    public void Initialize(Action close)
    {
        var header = new PanelHeader();
        header.Initialize("Configurações", close);
        AddThemeConstantOverride("separation", 12);
        AddChild(header);
        AddChild(_volumeLabel);
        AddChild(CreateVolumeSlider());
        AddChild(CreateToggle("Tela cheia", GameSettings.IsFullscreen, GameSettings.ChangeWindowMode));
        AddChild(CreateToggle(
            "Barra de vida sobre o personagem", GameSettings.ShowsHealthBar, GameSettings.ChangeHealthBar));
        AddChild(CreateToggle("Barra de mana abaixo da vida", GameSettings.ShowsManaBar, GameSettings.ChangeManaBar));
        AddChild(CreateToggle(
            "Sem clarões nem efeitos de área (recomendado)", GameSettings.ReducesFlashes, GameSettings.ChangeFlashReduction));
        AddChild(CreateLeftClickRow());
        AddChild(_areaMapOpacityLabel);
        AddChild(CreateAreaMapOpacitySlider());
        AddChild(CreateBackButton(close));
        ShowVolume();
        ShowAreaMapOpacity();
    }

    private static CheckButton CreateToggle(string text, bool isOn, Action<bool> change)
    {
        var toggle = new CheckButton { Text = text, ButtonPressed = isOn, FocusMode = FocusModeEnum.None };
        toggle.Toggled += isPressed => change(isPressed);
        return toggle;
    }

    private static HBoxContainer CreateLeftClickRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(new Label { Text = "Botão esquerdo", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var picker = new OptionButton { FocusMode = FocusModeEnum.None };
        picker.AddItem("Ataque básico", (int)LeftClickAction.Attack);
        picker.AddItem("Andar (Shift + esquerdo ataca)", (int)LeftClickAction.Move);
        picker.Select(picker.GetItemIndex((int)GameSettings.LeftClickAction));
        picker.ItemSelected += index => GameSettings.ChangeLeftClickAction((LeftClickAction)picker.GetItemId((int)index));
        row.AddChild(picker);
        return row;
    }

    private static Button CreateBackButton(Action close)
    {
        var button = new Button { Text = "Voltar", FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
        button.Pressed += close;
        return button;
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

    private HSlider CreateAreaMapOpacitySlider()
    {
        var slider = new HSlider
        {
            MinValue = 0.2d,
            MaxValue = 1d,
            Step = 0.05d,
            Value = GameSettings.AreaMapOpacity,
            Scrollable = false,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0f, 24f)
        };
        slider.ValueChanged += opacity =>
        {
            GameSettings.ChangeAreaMapOpacity((float)opacity);
            ShowAreaMapOpacity();
        };
        slider.DragEnded += _ => GameSettings.Save();
        return slider;
    }

    private void ShowAreaMapOpacity()
    {
        _areaMapOpacityLabel.Text = $"Mapa da área (Tab)  {GameSettings.AreaMapOpacity * 100f:0}%";
    }

    private void ShowVolume()
    {
        _volumeLabel.Text = $"Volume  {GameSettings.Volume * 100f:0}%";
    }
}
