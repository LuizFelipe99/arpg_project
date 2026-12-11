using Godot;

namespace ArpgBase.Interface;

public partial class PanelTabs : HBoxContainer
{
    private readonly List<Button> _tabButtons = [];

    public event Action<int>? TabSelected;

    public void Initialize(IReadOnlyList<string> titles, int activeIndex)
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
            tabButton.Pressed += () => TabSelected?.Invoke(selectedIndex);
            _tabButtons.Add(tabButton);
            AddChild(tabButton);
        }

        Select(activeIndex);
    }

    public void Select(int activeIndex)
    {
        for (var tabIndex = 0; tabIndex < _tabButtons.Count; tabIndex++)
        {
            _tabButtons[tabIndex].Disabled = tabIndex == activeIndex;
        }
    }
}
