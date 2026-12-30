using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public partial class MarketSuggestionField : LineEdit
{
    private const int MaximumSuggestionCount = 60;
    private const int VisibleSuggestionCount = 14;
    private const int WheelRowCount = 3;
    private const int IconSize = 22;
    private const float RowHeight = 28f;
    private const float ListPadding = 12f;
    private const int ListLayer = 60;

    private static readonly Color StatColor = new(0.62f, 0.85f, 1f);
    private static readonly Color BaseColor = new(0.96f, 0.9f, 0.78f);
    private static readonly StyleBoxFlat ListStyle = CreateListStyle();

    private readonly ItemList _list = new()
    {
        Visible = false,
        TopLevel = true,
        ZIndex = ListLayer,
        FocusMode = FocusModeEnum.None,
        FixedIconSize = new Vector2I(IconSize, IconSize)
    };

    private IReadOnlyList<MarketSuggestion> _suggestions = [];
    private TouchListScroll _touchScroll = null!;
    private MarketCatalog _marketCatalog = null!;

    public event Action<MarketSuggestion>? SuggestionChosen;

    public void Initialize(MarketCatalog marketCatalog)
    {
        _marketCatalog = marketCatalog;
        PlaceholderText = Localize("Digite um item ou um atributo e escolha na lista");
        ClearButtonEnabled = true;
        MaxLength = MarketRules.MaximumSearchLength;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _list.AddThemeStyleboxOverride("panel", ListStyle);
        _list.GuiInput += HandleListInput;
        _touchScroll = new TouchListScroll(_list);
        AddChild(_list);
        TextChanged += _ => Suggest();
        FocusEntered += Suggest;
        FocusExited += _list.Hide;
        VisibilityChanged += _list.Hide;
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (!_list.Visible || inputEvent is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        switch (key.Keycode)
        {
            case Key.Down:
                Highlight(1);
                break;
            case Key.Up:
                Highlight(-1);
                break;
            case Key.Enter or Key.KpEnter:
                Choose(_list.GetSelectedItems().FirstOrDefault());
                break;
            case Key.Escape:
                _list.Hide();
                break;
            default:
                return;
        }

        AcceptEvent();
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (_list.Visible
            && inputEvent is InputEventMouseButton { Pressed: true } click
            && !_list.GetGlobalRect().HasPoint(click.Position)
            && !GetGlobalRect().HasPoint(click.Position))
        {
            ReleaseFocus();
        }
    }

    private void HandleListInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseMotion motion)
        {
            _touchScroll.Follow(motion);
            return;
        }

        if (inputEvent is not InputEventMouseButton button)
        {
            return;
        }

        _list.AcceptEvent();
        switch (button.ButtonIndex)
        {
            case MouseButton.WheelUp when button.Pressed:
                ScrollList(-WheelRowCount);
                break;
            case MouseButton.WheelDown when button.Pressed:
                ScrollList(WheelRowCount);
                break;
            case MouseButton.Left when button.Pressed:
                _touchScroll.Begin();
                break;
            case MouseButton.Left when !_touchScroll.IsDragging:
                Choose(_list.GetItemAtPosition(button.Position, true));
                break;
        }
    }

    private void ScrollList(int rowCount)
    {
        _list.GetVScrollBar().Value += rowCount * RowHeight;
    }

    private static StyleBoxFlat CreateListStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = InterfacePalette.Night with { A = 0.98f },
            BorderColor = InterfacePalette.Portal,
            ContentMarginLeft = 6f,
            ContentMarginRight = 6f,
            ContentMarginTop = 4f,
            ContentMarginBottom = 4f
        };
        style.SetBorderWidthAll(1);
        return style;
    }

    private void Suggest()
    {
        _suggestions = _marketCatalog.Suggest(Text).Take(MaximumSuggestionCount).ToList();
        _list.Clear();
        foreach (var suggestion in _suggestions)
        {
            AddSuggestion(suggestion);
        }

        _list.Visible = _suggestions.Count > 0 && IsVisibleInTree();
        if (!_list.Visible)
        {
            return;
        }

        _list.Select(0);
        _list.GlobalPosition = GlobalPosition + Vector2.Down * Size.Y;
        _list.Size = new Vector2(Size.X, Math.Min(_suggestions.Count, VisibleSuggestionCount) * RowHeight + ListPadding);
    }

    private void AddSuggestion(MarketSuggestion suggestion)
    {
        if (suggestion.Base is { } definition)
        {
            var baseIndex = _list.AddItem(suggestion.Label, GD.Load<Texture2D>(definition.IconPath));
            _list.SetItemCustomFgColor(baseIndex, BaseColor);
            return;
        }

        _list.SetItemCustomFgColor(_list.AddItem(Localize($"Atributo: {suggestion.Label}")), StatColor);
    }

    private void Highlight(int step)
    {
        var index = Math.Clamp(_list.GetSelectedItems().FirstOrDefault() + step, 0, _suggestions.Count - 1);
        _list.Select(index);
        _list.EnsureCurrentIsVisible();
    }

    private void Choose(int index)
    {
        if (index < 0 || index >= _suggestions.Count)
        {
            return;
        }

        var suggestion = _suggestions[index];
        Clear();
        ReleaseFocus();
        SuggestionChosen?.Invoke(suggestion);
    }
}
