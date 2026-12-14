using Godot;

namespace ArpgBase.Players;

public partial class PlayerCamera : Camera2D
{
    private const float GlideSeconds = 1f;
    private const float ComfortMargin = 0.6f;
    private const float SightMargin = 0.8f;
    private const float CatchUpRatio = 1.25f;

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
        return !Enabled || IsWithin(position - GetScreenCenterPosition(), SightMargin);
    }

    public void Hold(Vector2 displacement)
    {
        _glide?.Kill();
        Offset -= displacement;
    }

    public void Release()
    {
        _glide?.Kill();
        var comfortOffset = ClampToComfort(Offset);
        if (comfortOffset.IsEqualApprox(Offset))
        {
            return;
        }

        _glide = CreateTween().SetProcessMode(Tween.TweenProcessMode.Physics);
        _glide.TweenProperty(this, "offset", comfortOffset, GlideSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);
    }

    public void FollowStep(Vector2 heroDisplacement)
    {
        if (Offset == Vector2.Zero || _glide?.IsRunning() == true)
        {
            return;
        }

        var heldOffset = Offset - heroDisplacement;
        Offset = heldOffset.MoveToward(Vector2.Zero, heroDisplacement.Length() * CatchUpRatio);
    }

    public void Recenter()
    {
        _glide?.Kill();
        Offset = Vector2.Zero;
    }

    private Vector2 ClampToComfort(Vector2 offset)
    {
        var halfView = GetHalfView(ComfortMargin);
        return new Vector2(
            Mathf.Clamp(offset.X, -halfView.X, halfView.X),
            Mathf.Clamp(offset.Y, -halfView.Y, halfView.Y));
    }

    private bool IsWithin(Vector2 offset, float margin)
    {
        var halfView = GetHalfView(margin);
        return Mathf.Abs(offset.X) <= halfView.X && Mathf.Abs(offset.Y) <= halfView.Y;
    }

    private Vector2 GetHalfView(float margin)
    {
        return GetViewportRect().Size / Zoom * 0.5f * margin;
    }
}
