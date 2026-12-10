using Godot;

namespace ArpgBase.Enemies;

public partial class FallenBody : Node2D
{
    private const double RestSeconds = 0.5;
    private const double FadeSeconds = 0.5;

    private Sprite2D _body = null!;
    private AnimationTrack _death = null!;

    public static FallenBody Create(Vector2 position, Sprite2D livingBody, AnimationTrack death)
    {
        var body = new Sprite2D
        {
            Texture = livingBody.Texture,
            Hframes = livingBody.Hframes,
            Vframes = livingBody.Vframes,
            FrameCoords = new Vector2I(0, death.Row),
            Position = livingBody.Position,
            Offset = livingBody.Offset,
            Scale = livingBody.Scale,
            FlipH = livingBody.FlipH
        };
        var fallenBody = new FallenBody { Position = position, _body = body, _death = death };
        fallenBody.AddChild(body);
        return fallenBody;
    }

    public override void _Ready()
    {
        var fallTween = CreateTween();
        for (var frameIndex = 1; frameIndex < _death.FrameCount; frameIndex++)
        {
            fallTween.TweenInterval(1d / _death.FramesPerSecond);
            fallTween.TweenProperty(_body, "frame_coords", new Vector2I(frameIndex, _death.Row), 0d);
        }

        fallTween.TweenInterval(RestSeconds);
        fallTween.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        fallTween.TweenCallback(Callable.From(QueueFree));
    }
}
