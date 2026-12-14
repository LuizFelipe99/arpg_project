using Godot;

namespace ArpgBase.Players;

public partial class PlayerCamera : Camera2D
{
    private const float NearbyGlideSeconds = 0.7f;
    private const float DistantGlideSeconds = 0.4f;
    private const float VisibleMargin = 0.85f;

    private Tween? _glide;

    public void ConfigureLimits(Rect2 bounds)
    {
        LimitLeft = (int)bounds.Position.X;
        LimitTop = (int)bounds.Position.Y;
        LimitRight = (int)bounds.End.X;
        LimitBottom = (int)bounds.End.Y;
    }

    public void Hold(Vector2 displacement)
    {
        _glide?.Kill();
        Offset -= displacement;
    }

    public void Release()
    {
        _glide?.Kill();
        var glideSeconds = IsInView(-Offset) ? NearbyGlideSeconds : DistantGlideSeconds;
        _glide = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _glide.TweenProperty(this, "offset", Vector2.Zero, glideSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);
    }

    public void Recenter()
    {
        _glide?.Kill();
        Offset = Vector2.Zero;
    }

    private bool IsInView(Vector2 position)
    {
        var halfView = GetViewportRect().Size / Zoom * 0.5f * VisibleMargin;
        return Mathf.Abs(position.X) <= halfView.X && Mathf.Abs(position.Y) <= halfView.Y;
    }
}
