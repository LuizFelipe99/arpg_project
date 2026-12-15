using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class EssenceCounterRow : HBoxContainer
{
    private const int IconWidth = 22;

    private static readonly Color EmptyColor = new(1f, 1f, 1f, 0.35f);

    private readonly Dictionary<EssenceDefinition, Button> _counterButtons = [];

    public event Action<EssenceDefinition, bool>? EssenceClicked;

    public void Initialize(string title, IReadOnlyList<EssenceDefinition> essences)
    {
        AddThemeConstantOverride("separation", 6);
        if (title.Length > 0)
        {
            var titleLabel = new Label { Text = title, Modulate = new Color(1f, 1f, 1f, 0.7f) };
            titleLabel.AddThemeFontSizeOverride("font_size", 13);
            AddChild(titleLabel);
        }

        foreach (var essence in essences)
        {
            AddChild(CreateCounterButton(essence));
        }
    }

    public void Display(Func<string, int> countEssence, string clickHint)
    {
        foreach (var (essence, counterButton) in _counterButtons)
        {
            var count = countEssence(essence.Id);
            counterButton.Text = $"×{count:N0}";
            counterButton.Modulate = count == 0 ? EmptyColor : Colors.White;
            counterButton.TooltipText = clickHint.Length == 0 ? essence.Name : $"{essence.Name}\n{clickHint}";
        }
    }

    private Button CreateCounterButton(EssenceDefinition essence)
    {
        var counterButton = new Button
        {
            Icon = GD.Load<Texture2D>(essence.IconPath),
            ExpandIcon = true,
            FocusMode = FocusModeEnum.None,
            Flat = true,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            CustomMinimumSize = new Vector2(54f, 30f)
        };
        counterButton.AddThemeConstantOverride("icon_max_width", IconWidth);
        counterButton.AddThemeFontSizeOverride("font_size", 14);
        counterButton.Pressed += () => EssenceClicked?.Invoke(essence, Input.IsKeyPressed(Key.Shift));
        _counterButtons[essence] = counterButton;
        return counterButton;
    }
}
