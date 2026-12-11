using Godot;

namespace ArpgBase.Interface;

public partial class PanelTabs : HBoxContainer
{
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
                Disabled = tabIndex == activeIndex,
                FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            tabButton.Pressed += () => TabSelected?.Invoke(selectedIndex);
            AddChild(tabButton);
        }
    }
}
