using ArpgBase.Core;
using ArpgBase.Interface;
using Godot;

namespace ArpgBase.Players;

public partial class PlayerCamera : Camera2D
{
    private const float SightMargin = 0.8f;
    private const float FarthestZoom = 0.6f;
    private const float ClosestZoom = 1.2f;
    private const float ZoomStep = 0.1f;
    private const float ZoomSeconds = 0.25f;

    private const float SettledDistance = 0.5f;
    private const float SettledSpeed = 5f;

    private Tween? _zoomGlide;
    private float _targetZoom = 1f;
    private Node2D _hero = null!;
    private Node2D _light = null!;
    private Vector2 _lightRestPosition;
    private FollowMode _followMode;
    private Vector2 _focus;
    private Vector2 _glideVelocity;
    private float _slack;
    private float _glideSeconds;
    private float _maximumSpeed;

    private enum FollowMode
    {
        Fixed,
        Loose,
        Settling
    }

    public override void _Ready()
    {
        _targetZoom = ClampZoom(GameSettings.CameraZoom);
        ShowTargetZoom();
        InterfaceScale.Changed += ShowTargetZoom;
        _hero = GetParent<Node2D>();
        _light = GetNode<Node2D>("../Light");
        _lightRestPosition = _light.Position;
    }

    public override void _ExitTree()
    {
        InterfaceScale.Changed -= ShowTargetZoom;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_followMode == FollowMode.Fixed)
        {
            return;
        }

        var elapsedSeconds = (float)delta;
        if (_followMode == FollowMode.Settling)
        {
            AdvanceSettling(elapsedSeconds);
            return;
        }

        var heroOffset = _hero.GlobalPosition - _focus;
        var excess = heroOffset - heroOffset.LimitLength(_slack);
        _focus = Glide(_focus, _focus + excess, elapsedSeconds);
        ShiftView(_focus - _hero.GlobalPosition);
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

    public void FollowLoosely(float slack, float glideSeconds, float maximumSpeed)
    {
        if (!Enabled)
        {
            return;
        }

        _slack = slack;
        _glideSeconds = glideSeconds;
        _maximumSpeed = maximumSpeed;
        _focus = _hero.GlobalPosition + Position;
        _followMode = FollowMode.Loose;
    }

    public void Settle()
    {
        if (_followMode != FollowMode.Loose)
        {
            return;
        }

        _followMode = FollowMode.Settling;
    }

    public void Recenter()
    {
        if (_followMode == FollowMode.Fixed)
        {
            return;
        }

        _followMode = FollowMode.Fixed;
        _glideVelocity = Vector2.Zero;
        ShiftView(Vector2.Zero);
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

    private void AdvanceSettling(float elapsedSeconds)
    {
        var offset = Glide(Position, Vector2.Zero, elapsedSeconds);
        if (offset.Length() <= SettledDistance && _glideVelocity.Length() <= SettledSpeed)
        {
            Recenter();
            return;
        }

        ShiftView(offset);
    }

    private void ShiftView(Vector2 offset)
    {
        Position = offset;
        _light.Position = _lightRestPosition + offset;
    }

    private Vector2 Glide(Vector2 current, Vector2 target, float elapsedSeconds)
    {
        var stiffness = 2f / _glideSeconds;
        var step = stiffness * elapsedSeconds;
        var decay = 1f / (1f + step + 0.48f * step * step + 0.235f * step * step * step);
        var remaining = (current - target).LimitLength(_maximumSpeed * _glideSeconds);
        var impulse = (_glideVelocity + stiffness * remaining) * elapsedSeconds;
        _glideVelocity = (_glideVelocity - stiffness * impulse) * decay;
        return current - remaining + (remaining + impulse) * decay;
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
        _zoomGlide.TweenProperty(this, "zoom", FindWorldZoom(), ZoomSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _zoomGlide.Finished += () => GameSettings.ChangeCameraZoom(_targetZoom);
    }

    private void ShowTargetZoom()
    {
        _zoomGlide?.Kill();
        Zoom = FindWorldZoom();
    }

    private Vector2 FindWorldZoom() => Vector2.One * (_targetZoom / InterfaceScale.Factor);

    private static float ClampZoom(float zoom)
    {
        return Mathf.Snapped(Mathf.Clamp(zoom, FarthestZoom, ClosestZoom), ZoomStep);
    }
}
