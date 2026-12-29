using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class PanelTabs : HBoxContainer
{
    private const int DefaultFontSize = 14;

    private static readonly Color ActiveTitleColor = InterfacePalette.Portal;
    private static readonly StyleBoxFlat ActiveStyle = CreateActiveStyle();

    private readonly List<Button> _tabButtons = [];

    public event Action<int>? TabSelected;

    public void Initialize(IReadOnlyList<string> titles, int activeIndex, int fontSize = DefaultFontSize)
    {
        AddThemeConstantOverride("separation", 6);
        for (var tabIndex = 0; tabIndex < titles.Count; tabIndex++)
        {
            var selectedIndex = tabIndex;
            var tabButton = new Button
            {
                Text = titles[tabIndex],
                FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            tabButton.AddThemeFontSizeOverride("font_size", fontSize);
            tabButton.AddThemeColorOverride("font_disabled_color", ActiveTitleColor);
            tabButton.AddThemeStyleboxOverride("disabled", ActiveStyle);
            tabButton.Pressed += () => TabSelected?.Invoke(selectedIndex);
            _tabButtons.Add(tabButton);
            AddChild(tabButton);
        }

        Select(activeIndex);
    }

    private static StyleBoxFlat CreateActiveStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = InterfacePalette.Chosen,
            BorderColor = InterfacePalette.Portal,
            ContentMarginLeft = 12f,
            ContentMarginRight = 12f,
            ContentMarginTop = 4f,
            ContentMarginBottom = 4f
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(7);
        style.CornerDetail = 1;
        return style;
    }

    public void Rename(int tabIndex, string title) => _tabButtons[tabIndex].Text = title;

    public void Paint(int tabIndex, Color color) => _tabButtons[tabIndex].Modulate = color;

    public void Select(int activeIndex)
    {
        for (var tabIndex = 0; tabIndex < _tabButtons.Count; tabIndex++)
        {
            _tabButtons[tabIndex].Disabled = tabIndex == activeIndex;
        }
    }
}
