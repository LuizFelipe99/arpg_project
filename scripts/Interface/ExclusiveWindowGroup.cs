using Godot;

namespace ArpgBase.Interface;

public sealed class ExclusiveWindowGroup
{
    private readonly List<Control> _windows = [];

    public void Add(Control window)
    {
        _windows.Add(window);
        window.VisibilityChanged += () => HideOthers(window);
    }

    public void HideAll()
    {
        foreach (var window in _windows)
        {
            window.Visible = false;
        }
    }

    private void HideOthers(Control shownWindow)
    {
        if (!shownWindow.Visible)
        {
            return;
        }

        foreach (var window in _windows.Where(window => window != shownWindow))
        {
            window.Visible = false;
        }
    }
}
