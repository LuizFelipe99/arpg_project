using Godot;

namespace ArpgBase.Interface;

public partial class ItemFlightLayer : Control
{
    private const float FlightSeconds = 0.2f;

    private readonly Dictionary<TextureRect, Action> _landingsByIcon = [];

    public ItemFlightLayer()
    {
        TopLevel = true;
        MouseFilter = MouseFilterEnum.Ignore;
        Position = Vector2.Zero;
    }

    public void Launch(Texture2D icon, Rect2 origin, Rect2 destination, Action landed)
    {
        var flyingIcon = new TextureRect
        {
            Texture = icon,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore,
            Position = origin.Position,
            Size = origin.Size
        };
        AddChild(flyingIcon);
        _landingsByIcon[flyingIcon] = landed;

        var flightTween = flyingIcon.CreateTween().SetParallel()
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Cubic);
        flightTween.TweenProperty(flyingIcon, "position", destination.Position, FlightSeconds);
        flightTween.TweenProperty(flyingIcon, "size", destination.Size, FlightSeconds);
        flightTween.Chain().TweenCallback(Callable.From(() => Land(flyingIcon)));
    }

    public void LandAll()
    {
        foreach (var flyingIcon in _landingsByIcon.Keys.ToList())
        {
            Land(flyingIcon);
        }
    }

    private void Land(TextureRect flyingIcon)
    {
        if (!_landingsByIcon.Remove(flyingIcon, out var landed))
        {
            return;
        }

        flyingIcon.QueueFree();
        landed();
    }
}
