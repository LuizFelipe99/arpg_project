using Godot;

namespace ArpgBase.Players;

public partial class PlayerCamera : Camera2D
{
    private const float GlideSeconds = 0.8f;
    private const float SightMargin = 0.8f;

    private Tween? _glide;

    public void ConfigureLimits(Rect2 bounds)
    {
        LimitLeft = (int)bounds.Position.X;
        LimitTop = (int)bounds.Position.Y;
        LimitRight = (int)bounds.End.X;
        LimitBottom = (int)bounds.End.Y;
    }

    public bool CanSee(Vector2 position)
    {
        if (!Enabled)
        {
            return true;
        }

        var halfView = GetViewportRect().Size / Zoom * 0.5f * SightMargin;
        var offset = position - GetScreenCenterPosition();
        return Mathf.Abs(offset.X) <= halfView.X && Mathf.Abs(offset.Y) <= halfView.Y;
    }

    public void Hold(Vector2 displacement)
    {
        _glide?.Kill();
        Offset -= displacement;
    }

    public void Release()
    {
        _glide?.Kill();
        if (Offset == Vector2.Zero)
        {
            return;
        }

        _glide = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _glide.TweenProperty(this, "offset", Vector2.Zero, GlideSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);
    }

    public void Recenter()
    {
        _glide?.Kill();
        Offset = Vector2.Zero;
    }
}
