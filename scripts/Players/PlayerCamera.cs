using ArpgBase.Core;
using Godot;

namespace ArpgBase.Players;

public partial class PlayerCamera : Camera2D
{
    private const float GlideSeconds = 0.8f;
    private const float SightMargin = 0.8f;
    private const float FarthestZoom = 0.6f;
    private const float ClosestZoom = 1.2f;
    private const float ZoomStep = 0.1f;
    private const float ZoomSeconds = 0.25f;

    private Tween? _glide;
    private Tween? _zoomGlide;
    private float _targetZoom = 1f;

    public override void _Ready()
    {
        _targetZoom = ClampZoom(GameSettings.CameraZoom);
        Zoom = Vector2.One * _targetZoom;
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!Enabled || inputEvent is not InputEventMouseButton { Pressed: true } mouseButton)
        {
            return;
        }

        if (mouseButton.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown))
        {
            return;
        }

        if (GetViewport().GuiGetHoveredControl() is not null)
        {
            return;
        }

        var zoomDirection = mouseButton.ButtonIndex == MouseButton.WheelUp ? 1f : -1f;
        GlideToZoom(_targetZoom + zoomDirection * ZoomStep);
        GetViewport().SetInputAsHandled();
    }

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

    private void GlideToZoom(float requestedZoom)
    {
        var nextZoom = ClampZoom(requestedZoom);
        if (Mathf.IsEqualApprox(nextZoom, _targetZoom))
        {
            return;
        }

        _targetZoom = nextZoom;
        _zoomGlide?.Kill();
        _zoomGlide = CreateTween();
        _zoomGlide.TweenProperty(this, "zoom", Vector2.One * _targetZoom, ZoomSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _zoomGlide.Finished += () => GameSettings.ChangeCameraZoom(_targetZoom);
    }

    private static float ClampZoom(float zoom)
    {
        return Mathf.Snapped(Mathf.Clamp(zoom, FarthestZoom, ClosestZoom), ZoomStep);
    }
}
