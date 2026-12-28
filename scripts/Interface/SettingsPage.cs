using ArpgBase.Audio;
using ArpgBase.Core;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public partial class SettingsPage : VBoxContainer
{
    private static readonly Vector2 ButtonSize = new(320f, 40f);
    private static readonly Vector2 SliderSize = new(0f, 16f);

    private static (string Name, float Factor)[] InterfaceSizes =>
    [
        (Localize("Compacta"), InterfaceScale.Compact),
        (Localize("Média"), InterfaceScale.Medium),
        (Localize("Grande"), InterfaceScale.Large)
    ];

    private readonly Label _areaMapOpacityLabel = new();
    private readonly Label _spellBrightnessLabel = new();

    public event Action? LanguageApplicationRequested;

    public void Initialize(Action close)
    {
        var header = new PanelHeader();
        header.Initialize(Localize("Configurações"), close);
        AddThemeConstantOverride("separation", 1);
        AddChild(header);
        AddChild(CreateLanguageRow());
        AddChild(CreateVolumeRow(AudioChannel.Master, Localize("Volume geral")));
        AddChild(CreateVolumeRow(AudioChannel.Music, Localize("Música")));
        AddChild(CreateVolumeRow(AudioChannel.Effects, Localize("Efeitos")));
        AddDesktopRow(CreateToggle(Localize("Tela cheia"), GameSettings.IsFullscreen, GameSettings.ChangeWindowMode));
        AddChild(CreateToggle(
            Localize("Barra de vida sobre o personagem"), GameSettings.ShowsHealthBar, GameSettings.ChangeHealthBar));
        AddChild(CreateToggle(Localize("Barra de mana abaixo da vida"), GameSettings.ShowsManaBar, GameSettings.ChangeManaBar));
        AddChild(CreateToggle(Localize("Clima nos mapas (folhas, neve, cinzas)"), GameSettings.ShowsWeather, GameSettings.ChangeWeather));
        AddChild(CreateToggle(
            Localize("Sem clarões nem efeitos de área (recomendado)"), GameSettings.ReducesFlashes, GameSettings.ChangeFlashReduction));
        AddChild(_spellBrightnessLabel);
        AddChild(CreateSpellBrightnessSlider());
        AddChild(CreateToggle(
            Localize("Mostrar FPS no canto da tela"), GameSettings.ShowsFrameRate, GameSettings.ChangeFrameRateDisplay));
        AddChild(CreateToggle(
            Localize("Abreviar o dano na tela (10k, 1M)"),
            GameSettings.AbbreviatesDamage,
            GameSettings.ChangeDamageAbbreviation));
        AddChild(CreateToggle(Localize("Mostrar as falas da história"), GameSettings.ShowsStory, GameSettings.ChangeStoryDisplay));
        AddChild(CreateToggle(Localize("Mostrar as missões na tela e no mapa"), GameSettings.ShowsQuests, GameSettings.ChangeQuestDisplay));
        AddDesktopRow(CreateInterfaceSizeRow());
        AddDesktopRow(CreateLeftClickRow());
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

    private LanguagePicker CreateLanguageRow()
    {
        var applyButton = new Button { Visible = false, FocusMode = FocusModeEnum.None };
        applyButton.Pressed += () => LanguageApplicationRequested?.Invoke();
        var languagePicker = new LanguagePicker();
        languagePicker.LanguageChosen += () => ShowLanguageChange(applyButton);
        languagePicker.AddChild(applyButton);
        return languagePicker;
    }

    private static void ShowLanguageChange(Button applyButton)
    {
        var applyText = Localizable("Aplicar (volta aos personagens)");
        applyButton.Text = GameSettings.Language == GameLanguage.English ? ToEnglish(applyText) : applyText;
        applyButton.Visible = GameSettings.Language != CurrentLanguage;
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
        return CreatePickerRow(Localize("Tamanho da interface"), picker);
    }

    private void AddDesktopRow(Control row)
    {
        row.Visible = !MobilePlatform.IsActive;
        AddChild(row);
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
        picker.AddItem(Localize("Ataque básico"), (int)LeftClickAction.Attack);
        picker.AddItem(Localize("Andar (Shift + esquerdo ataca)"), (int)LeftClickAction.Move);
        picker.Select(picker.GetItemIndex((int)GameSettings.LeftClickAction));
        picker.ItemSelected += index => GameSettings.ChangeLeftClickAction((LeftClickAction)picker.GetItemId((int)index));
        return CreatePickerRow(Localize("Botão esquerdo"), picker);
    }

    private static Button CreateBackButton(Action close)
    {
        var button = new Button { Text = Localize("Voltar"), FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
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
            CustomMinimumSize = SliderSize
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
            CustomMinimumSize = SliderSize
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
        _areaMapOpacityLabel.Text = MobilePlatform.HideKeys(Localize($"Mapa da área (Tab)  {GameSettings.AreaMapOpacity * 100f:0}%"));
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
            CustomMinimumSize = SliderSize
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
        _spellBrightnessLabel.Text = Localize($"Brilho das magias  {GameSettings.SpellBrightness * 100f:0}%");
    }
}
