using Godot;

namespace ArpgBase.Players;

public partial class PlayerCamera : Camera2D
{
    private const float GlideSeconds = 0.35f;

    private Tween? _glide;

    public void ConfigureLimits(Rect2 bounds)
    {
        LimitLeft = (int)bounds.Position.X;
        LimitTop = (int)bounds.Position.Y;
        LimitRight = (int)bounds.End.X;
        LimitBottom = (int)bounds.End.Y;
    }

    public void GlideAfter(Vector2 displacement)
    {
        _glide?.Kill();
        Offset -= displacement;
        _glide = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _glide.TweenProperty(this, "offset", Vector2.Zero, GlideSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
    }
}
