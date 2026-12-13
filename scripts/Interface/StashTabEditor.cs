using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class StashTabEditor : HBoxContainer
{
    private static readonly Vector2 SwatchSize = new(22f, 22f);

    private readonly LineEdit _nameEdit = new()
    {
        CustomMinimumSize = new Vector2(150f, 0f),
        MaxLength = 24,
        PlaceholderText = "Nome da aba"
    };

    private AccountStash _stash = null!;
    private int _tabIndex = -1;

    public void Initialize(AccountStash stash)
    {
        _stash = stash;
        AddThemeConstantOverride("separation", 4);
        _nameEdit.TextSubmitted += _ => Confirm();
        AddChild(_nameEdit);
        foreach (var colorHex in stash.Rules.TabColors)
        {
            AddChild(CreateSwatch(colorHex));
        }

        var confirmButton = new Button { Text = "OK", FocusMode = FocusModeEnum.None };
        confirmButton.Pressed += Confirm;
        AddChild(confirmButton);
        Visible = false;
    }

    public void Open(int tabIndex)
    {
        _tabIndex = tabIndex;
        _nameEdit.Text = _stash.Tabs[tabIndex].Name;
        Visible = true;
        _nameEdit.GrabFocus();
        _nameEdit.SelectAll();
    }

    public void Close()
    {
        _tabIndex = -1;
        _nameEdit.ReleaseFocus();
        Visible = false;
    }

    private Button CreateSwatch(string colorHex)
    {
        var swatch = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = SwatchSize };
        var style = new StyleBoxFlat { BgColor = Color.FromHtml(colorHex) };
        style.SetCornerRadiusAll(3);
        foreach (var styleName in new[] { "normal", "hover", "pressed" })
        {
            swatch.AddThemeStyleboxOverride(styleName, style);
        }

        swatch.Pressed += () => Recolor(colorHex);
        return swatch;
    }

    private void Recolor(string colorHex)
    {
        if (_tabIndex < 0)
        {
            return;
        }

        _stash.Recolor(_tabIndex, colorHex);
    }

    private void Confirm()
    {
        if (_tabIndex >= 0)
        {
            _stash.Rename(_tabIndex, _nameEdit.Text);
        }

        Close();
    }
}
