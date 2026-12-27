using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed record SpellEffectSpec(
    IEffectPainter Painter,
    Vector2 Position,
    float Radius,
    ElementPalette Palette,
    float Seconds,
    float Angle = 0f)
{
    public float Side => Mathf.Cos(Angle) < 0f ? -1f : 1f;
}

public partial class SpellEffect : Node2D
{
    private const float FadeInSeconds = 0.09f;
    private const float FadeOutStart = 0.45f;

    private SpellEffectSpec _spec = null!;
    private float _elapsedSeconds;

    public Vector2 Center => _spec.Position;
    public float Radius => _spec.Radius;
    public float ElapsedSeconds => _elapsedSeconds;

    private float Progress => Mathf.Min(1f, _elapsedSeconds / _spec.Seconds);

    public void Initialize(SpellEffectSpec spec)
    {
        _spec = spec;
        Position = spec.Position;
        UseParentMaterial = true;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        SelfModulate = Colors.Transparent;
    }

    public override void _Process(double delta)
    {
        _elapsedSeconds += (float)delta;
        if (_elapsedSeconds >= _spec.Seconds)
        {
            QueueFree();
            return;
        }

        var fadeIn = Mathf.Min(1f, _elapsedSeconds / FadeInSeconds);
        SelfModulate = new Color(1f, 1f, 1f, fadeIn * (1f - Mathf.SmoothStep(FadeOutStart, 1f, Progress)));
        QueueRedraw();
    }

    public override void _Draw()
    {
        _spec.Painter.Paint(
            this, new EffectMoment(_spec.Radius, _spec.Palette, _elapsedSeconds, Progress, _spec.Angle, _spec.Side));
    }
}
