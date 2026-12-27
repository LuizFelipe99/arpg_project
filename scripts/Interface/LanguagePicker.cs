using ArpgBase.Core;
using Godot;

namespace ArpgBase.Interface;

public partial class LanguagePicker : HBoxContainer
{
    private const string Title = "Idioma / Language";
    private const int ScreenMargin = 12;

    private static readonly (GameLanguage Language, string Name)[] Languages =
    [
        (GameLanguage.Portuguese, "Português"),
        (GameLanguage.English, "English")
    ];

    private readonly OptionButton _picker = new() { FocusMode = FocusModeEnum.None };

    public event Action? LanguageChosen;

    public LanguagePicker()
    {
        AddThemeConstantOverride("separation", 10);
        foreach (var (_, name) in Languages)
        {
            _picker.AddItem(name);
        }

        _picker.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _picker.Select(Array.FindIndex(Languages, option => option.Language == GameSettings.Language));
        _picker.ItemSelected += ChooseLanguage;
        AddChild(new Label { Text = Title, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        AddChild(_picker);
    }

    public static LanguagePicker CreateForScreen(SceneTree tree, string scenePath)
    {
        var languagePicker = new LanguagePicker { GrowHorizontal = GrowDirection.Begin };
        languagePicker.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, ScreenMargin);
        languagePicker.LanguageChosen += () => GameSession.OpenScene(tree, scenePath);
        return languagePicker;
    }

    private void ChooseLanguage(long optionIndex)
    {
        GameSettings.ChangeLanguage(Languages[optionIndex].Language);
        LanguageChosen?.Invoke();
    }
}
