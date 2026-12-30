using ArpgBase.Interface.Theming;
using ArpgBase.Interface;
using Godot;

namespace ArpgBase.Mobile;

public partial class TouchButton : Control
{
    private const float DragDeadZone = 0.22f;
    private const float IconRatio = 1.15f;
    private const float RimWidth = 2.5f;
    private const int CaptionFontSize = 15;

    private static readonly Color BackgroundColor = InterfacePalette.Night with { A = 0.62f };
    private static readonly Color PressedColor = InterfacePalette.Chosen with { A = 0.78f };
    private static readonly Color RimColor = InterfacePalette.Portal with { A = 0.75f };
    private static readonly Color CooldownColor = new(0f, 0f, 0f, 0.62f);
    private static readonly Color UnavailableTint = new(0.42f, 0.42f, 0.5f, 0.8f);

    private Func<ActionSlotState>? _readState;
    private ActionSlotState _state;
    private Texture2D? _icon;
    private string _text = string.Empty;
    private float _radius;
    private Vector2 _grabPosition;
    private int? _touchIndex;

    public event Action? TouchStarted;
    public event Action<Vector2>? Dragged;
    public event Action? TouchEnded;

    public void Initialize(float radius, string text, Func<ActionSlotState>? readState = null)
    {
        _radius = radius;
        _text = text;
        _readState = readState;
        Size = CustomMinimumSize = Vector2.One * radius * 2f;
        PivotOffset = Vector2.One * radius;
        MouseFilter = MouseFilterEnum.Stop;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        RefreshState();
    }

    public void PlaceFromCorner(Vector2 corner, Vector2 centerOffset)
    {
        AnchorLeft = AnchorRight = corner.X;
        AnchorTop = AnchorBottom = corner.Y;
        OffsetLeft = centerOffset.X - _radius;
        OffsetRight = centerOffset.X + _radius;
        OffsetTop = centerOffset.Y - _radius;
        OffsetBottom = centerOffset.Y + _radius;
    }

    public override void _Process(double delta)
    {
        RefreshState();
    }

    public bool TryPress(int touchIndex, Vector2 position)
    {
        if (_touchIndex is not null || GetGlobalRect().GetCenter().DistanceTo(position) > _radius)
        {
            return false;
        }

        _touchIndex = touchIndex;
        _grabPosition = position;
        QueueRedraw();
        TouchStarted?.Invoke();
        return true;
    }

    public bool TryDrag(int touchIndex, Vector2 position)
    {
        if (_touchIndex != touchIndex)
        {
            return false;
        }

        var pull = ((position - _grabPosition) / _radius).LimitLength(1f);
        Dragged?.Invoke(pull.Length() < DragDeadZone ? Vector2.Zero : pull);
        return true;
    }

    public bool TryRelease(int touchIndex)
    {
        if (_touchIndex != touchIndex)
        {
            return false;
        }

        Release();
        return true;
    }

    public void Release()
    {
        if (_touchIndex is null)
        {
            return;
        }

        _touchIndex = null;
        QueueRedraw();
        TouchEnded?.Invoke();
    }

    public override void _Draw()
    {
        var center = Vector2.One * _radius;
        DrawCircle(center, _radius, _touchIndex is null ? BackgroundColor : PressedColor, antialiased: true);
        DrawIcon(center);
        DrawCooldown(center);
        DrawArc(center, _radius - RimWidth / 2f, 0f, Mathf.Tau, 48, RimColor, RimWidth, true);
        DrawCaption(center);
    }

    private void RefreshState()
    {
        if (_readState is null)
        {
            return;
        }

        var state = _readState();
        if (state == _state)
        {
            return;
        }

        if (state.IconPath != _state.IconPath)
        {
            _icon = GD.Load<Texture2D>(state.IconPath);
        }

        _state = state;
        QueueRedraw();
    }

    private void DrawIcon(Vector2 center)
    {
        if (_icon is null)
        {
            return;
        }

        var iconSize = Vector2.One * _radius * IconRatio;
        DrawTextureRect(
            _icon, new Rect2(center - iconSize / 2f, iconSize), false, _state.IsAvailable ? Colors.White : UnavailableTint);
    }

    private void DrawCooldown(Vector2 center)
    {
        if (_state.CooldownRatio <= 0f)
        {
            return;
        }

        var points = new List<Vector2> { center };
        var stepCount = Mathf.CeilToInt(32f * _state.CooldownRatio) + 1;
        for (var step = 0; step <= stepCount; step++)
        {
            var angle = -Mathf.Pi / 2f - Mathf.Tau * _state.CooldownRatio * step / stepCount;
            points.Add(center + Vector2.FromAngle(angle) * _radius);
        }

        DrawColoredPolygon([.. points], CooldownColor);
    }

    private void DrawCaption(Vector2 center)
    {
        var isLabel = _readState is null;
        if (!isLabel)
        {
            DrawText(_text, new Vector2(center.X, CaptionFontSize - 2f));
        }

        var caption = isLabel ? _text : _state.Caption;
        if (string.IsNullOrEmpty(caption))
        {
            return;
        }

        DrawText(caption, new Vector2(center.X, isLabel ? center.Y + CaptionFontSize / 3f : _radius * 2f - 4f));
    }

    private void DrawText(string text, Vector2 baselineCenter)
    {
        var font = GetThemeDefaultFont();
        var textWidth = font.GetStringSize(text, fontSize: CaptionFontSize).X;
        var baseline = baselineCenter + Vector2.Left * textWidth / 2f;
        DrawStringOutline(font, baseline, text, fontSize: CaptionFontSize, size: 5, modulate: Colors.Black);
        DrawString(font, baseline, text, fontSize: CaptionFontSize);
    }
}
