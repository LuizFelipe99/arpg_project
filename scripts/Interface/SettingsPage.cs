using ArpgBase.Audio;
using ArpgBase.Core;
using Godot;

namespace ArpgBase.Interface;

public partial class SettingsPage : VBoxContainer
{
    private static readonly Vector2 ButtonSize = new(320f, 40f);

    private static readonly (string Name, float Factor)[] InterfaceSizes =
    [
        ("Compacta", InterfaceScale.Compact),
        ("Média", InterfaceScale.Medium),
        ("Grande", InterfaceScale.Large)
    ];

    private readonly Label _areaMapOpacityLabel = new();
    private readonly Label _spellBrightnessLabel = new();

    public void Initialize(Action close)
    {
        var header = new PanelHeader();
        header.Initialize("Configurações", close);
        AddThemeConstantOverride("separation", 1);
        AddChild(header);
        AddChild(CreateVolumeRow(AudioChannel.Master, "Volume geral"));
        AddChild(CreateVolumeRow(AudioChannel.Music, "Música"));
        AddChild(CreateVolumeRow(AudioChannel.Effects, "Efeitos"));
        AddChild(CreateToggle("Tela cheia", GameSettings.IsFullscreen, GameSettings.ChangeWindowMode));
        AddChild(CreateToggle(
            "Barra de vida sobre o personagem", GameSettings.ShowsHealthBar, GameSettings.ChangeHealthBar));
        AddChild(CreateToggle("Barra de mana abaixo da vida", GameSettings.ShowsManaBar, GameSettings.ChangeManaBar));
        AddChild(CreateToggle("Clima nos mapas (folhas, neve, cinzas)", GameSettings.ShowsWeather, GameSettings.ChangeWeather));
        AddChild(CreateToggle(
            "Sem clarões nem efeitos de área (recomendado)", GameSettings.ReducesFlashes, GameSettings.ChangeFlashReduction));
        AddChild(_spellBrightnessLabel);
        AddChild(CreateSpellBrightnessSlider());
        AddChild(CreateToggle(
            "Mostrar FPS no canto da tela", GameSettings.ShowsFrameRate, GameSettings.ChangeFrameRateDisplay));
        AddChild(CreateToggle("Mostrar as falas da história", GameSettings.ShowsStory, GameSettings.ChangeStoryDisplay));
        AddChild(CreateToggle("Mostrar as missões na tela e no mapa", GameSettings.ShowsQuests, GameSettings.ChangeQuestDisplay));
        AddChild(CreateInterfaceSizeRow());
        AddChild(CreateLeftClickRow());
        AddChild(_areaMapOpacityLabel);
        AddChild(CreateAreaMapOpacitySlider());
        AddChild(CreateBackButton(close));
        ShowAreaMapOpacity();
        ShowSpellBrightness();
    }

    private static CheckButton CreateToggle(string text, bool isOn, Action<bool> change)
    {
        var toggle = new CheckButton { Text = text, ButtonPressed = isOn, FocusMode = FocusModeEnum.None };
        toggle.Toggled += isPressed => change(isPressed);
        return toggle;
    }

    private static HBoxContainer CreateInterfaceSizeRow()
    {
        var picker = new OptionButton { FocusMode = FocusModeEnum.None };
        foreach (var (name, _) in InterfaceSizes)
        {
            picker.AddItem(name);
        }

        picker.Select(Array.FindIndex(InterfaceSizes, size => Mathf.IsEqualApprox(size.Factor, GameSettings.InterfaceSize)));
        picker.ItemSelected += index => GameSettings.ChangeInterfaceSize(InterfaceSizes[index].Factor);
        return CreatePickerRow("Tamanho da interface", picker);
    }

    private static HBoxContainer CreatePickerRow(string title, OptionButton picker)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        row.AddChild(new Label { Text = title, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        row.AddChild(picker);
        return row;
    }

    private static HBoxContainer CreateLeftClickRow()
    {
        var picker = new OptionButton { FocusMode = FocusModeEnum.None };
        picker.AddItem("Ataque básico", (int)LeftClickAction.Attack);
        picker.AddItem("Andar (Shift + esquerdo ataca)", (int)LeftClickAction.Move);
        picker.Select(picker.GetItemIndex((int)GameSettings.LeftClickAction));
        picker.ItemSelected += index => GameSettings.ChangeLeftClickAction((LeftClickAction)picker.GetItemId((int)index));
        return CreatePickerRow("Botão esquerdo", picker);
    }

    private static Button CreateBackButton(Action close)
    {
        var button = new Button { Text = "Voltar", FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
        button.Pressed += close;
        return button;
    }

    private static VBoxContainer CreateVolumeRow(AudioChannel channel, string title)
    {
        var row = new VBoxContainer();
        var label = new Label();
        var slider = new HSlider
        {
            MaxValue = 1d,
            Step = 0.05d,
            Value = GameSettings.GetVolume(channel),
            Scrollable = false,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0f, 24f)
        };
        slider.ValueChanged += volume =>
        {
            GameSettings.ChangeVolume(channel, (float)volume);
            ShowVolume(label, channel, title);
        };
        slider.DragEnded += _ => GameSettings.Save();
        ShowVolume(label, channel, title);
        row.AddChild(label);
        row.AddChild(slider);
        return row;
    }

    private static void ShowVolume(Label label, AudioChannel channel, string title)
    {
        label.Text = $"{title}  {GameSettings.GetVolume(channel) * 100f:0}%";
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

    private HSlider CreateSpellBrightnessSlider()
    {
        var slider = new HSlider
        {
            MaxValue = 1d,
            Step = 0.05d,
            Value = GameSettings.SpellBrightness,
            Scrollable = false,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(0f, 24f)
        };
        slider.ValueChanged += brightness =>
        {
            GameSettings.ChangeSpellBrightness((float)brightness);
            ShowSpellBrightness();
        };
        slider.DragEnded += _ => GameSettings.Save();
        return slider;
    }

    private void ShowSpellBrightness()
    {
        _spellBrightnessLabel.Text = $"Brilho das magias  {GameSettings.SpellBrightness * 100f:0}%";
    }
}
