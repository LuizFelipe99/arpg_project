using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Mobile;

public partial class MoveStick : Control
{
    private const float Reach = 74f;
    private const float KnobRadius = 32f;
    private const float DeadZone = 0.18f;
    private const float ZoneWidthRatio = 0.4f;
    private const float ZoneHeightRatio = 0.68f;

    private static readonly Vector2 RestOffset = new(150f, -150f);
    private static readonly Color BaseTint = Colors.White with { A = 0.55f };
    private static readonly Color KnobTint = Colors.White with { A = 0.85f };

    private readonly Texture2D _base = CryptStyles.Load("round_button");
    private readonly Texture2D _knob = CryptStyles.Load("round_button_pressed");
    private int? _touchIndex;
    private Vector2 _center;
    private Vector2 _pull;

    public event Action<Vector2>? Moved;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Resized += QueueRedraw;
    }

    public bool TryPress(int touchIndex, Vector2 position)
    {
        if (_touchIndex is not null || !IsInsideZone(position))
        {
            return false;
        }

        _touchIndex = touchIndex;
        _center = position;
        Pull(position);
        return true;
    }

    public bool TryDrag(int touchIndex, Vector2 position)
    {
        if (_touchIndex != touchIndex)
        {
            return false;
        }

        Pull(position);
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
        _touchIndex = null;
        _pull = Vector2.Zero;
        QueueRedraw();
        Moved?.Invoke(Vector2.Zero);
    }

    public override void _Draw()
    {
        var center = _touchIndex is null ? new Vector2(RestOffset.X, Size.Y + RestOffset.Y) : _center;
        DrawDisc(_base, center, Reach, BaseTint);
        DrawDisc(_knob, center + _pull * Reach, KnobRadius, KnobTint);
    }

    private void DrawDisc(Texture2D texture, Vector2 center, float radius, Color tint)
    {
        var halfSize = Vector2.One * radius;
        DrawTextureRect(texture, new Rect2(center - halfSize, halfSize * 2f), false, tint);
    }

    private bool IsInsideZone(Vector2 position)
    {
        return position.X <= Size.X * ZoneWidthRatio && position.Y >= Size.Y * (1f - ZoneHeightRatio);
    }

    private void Pull(Vector2 position)
    {
        _pull = ((position - _center) / Reach).LimitLength(1f);
        QueueRedraw();
        Moved?.Invoke(_pull.Length() < DeadZone ? Vector2.Zero : _pull);
    }
}
