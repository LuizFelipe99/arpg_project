using ArpgBase.Combat.Visuals;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public readonly record struct SpellAreaSpec(
    SkillKind Kind,
    float Radius,
    int PulseCount,
    float PulseInterval,
    ElementPalette Palette,
    float TravelSpeed,
    Element Element,
    bool IsSustained = false,
    SkillVisual Visual = SkillVisual.Default);

public partial class SpellArea : Node2D
{
    private const float FadeInSeconds = 0.25f;
    private const float FadeOutSeconds = 0.5f;
    private const float SeekSpeed = 95f;
    private const float WhirlTurnSpeed = 7.4f;

    private SpellAreaSpec _spec;
    private IEffectPainter _painter = null!;
    private Node2D? _followedNode;
    private Vector2 _followOffset;
    private Vector2? _destination;
    private Func<Vector2, Vector2?>? _findPrey;
    private Func<float?>? _findWhirlAngle;
    private float _whirlAngle;
    private int _pulsesDone;
    private float _activeSeconds;
    private float _elapsedSeconds;

    public event Action<Vector2>? Pulsed;
    public event Action<Vector2>? Finished;

    private float Duration => _spec.PulseCount * _spec.PulseInterval;

    private float Opacity => _spec.IsSustained
        ? 1f
        : Mathf.Min(
            Mathf.Min(1f, _elapsedSeconds / FadeInSeconds),
            Mathf.Clamp((Duration - _activeSeconds) / FadeOutSeconds, 0f, 1f));

    public void Initialize(SpellAreaSpec spec)
    {
        _spec = spec;
        _painter = SpellPainters.ForArea(spec.Kind, spec.Visual, spec.Element);
        SelfModulate = Colors.Transparent;
    }

    public void Follow(Node2D node, Vector2 offset)
    {
        _followedNode = node;
        _followOffset = offset;
        Position = node.GlobalPosition + offset;
    }

    public void TurnWith(Func<float?> findWhirlAngle)
    {
        _findWhirlAngle = findWhirlAngle;
        _whirlAngle = findWhirlAngle() ?? 0f;
    }

    public void Travel(Vector2 origin, Vector2 destination)
    {
        Position = origin;
        _destination = destination;
    }

    public void Seek(Func<Vector2, Vector2?> findPrey)
    {
        _findPrey = findPrey;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (HasLostFollowedNode())
        {
            QueueFree();
            return;
        }

        var elapsedSeconds = (float)delta;
        _elapsedSeconds += elapsedSeconds;
        Turn(elapsedSeconds);
        SelfModulate = new Color(1f, 1f, 1f, Opacity);
        QueueRedraw();
        Move(elapsedSeconds);
        if (_destination is not null)
        {
            return;
        }

        _activeSeconds += elapsedSeconds;
        ReleaseDuePulses();
        if (_activeSeconds < Duration)
        {
            return;
        }

        Finished?.Invoke(GlobalPosition);
        QueueFree();
    }

    public override void _Draw()
    {
        _painter.Paint(
            this,
            new EffectMoment(_spec.Radius, _spec.Palette, _elapsedSeconds, Angle: _whirlAngle)
            {
                ActiveSeconds = _activeSeconds
            });
    }

    private bool HasLostFollowedNode()
    {
        return _followedNode is not null && !IsInstanceValid(_followedNode);
    }

    private void Turn(float elapsedSeconds)
    {
        if (_findWhirlAngle?.Invoke() is not { } whirlAngle)
        {
            _whirlAngle += WhirlTurnSpeed * elapsedSeconds;
            return;
        }

        _whirlAngle = whirlAngle;
    }

    private void Move(float elapsedSeconds)
    {
        if (_followedNode is not null)
        {
            Position = _followedNode.GlobalPosition + _followOffset;
            return;
        }

        if (_findPrey?.Invoke(Position) is { } preyPosition)
        {
            Position = Position.MoveToward(preyPosition, SeekSpeed * elapsedSeconds);
            return;
        }

        if (_destination is not { } destination)
        {
            return;
        }

        Position = Position.MoveToward(destination, _spec.TravelSpeed * elapsedSeconds);
        if (Position.IsEqualApprox(destination))
        {
            _destination = null;
        }
    }

    private void ReleaseDuePulses()
    {
        while (_pulsesDone < _spec.PulseCount && _activeSeconds >= _pulsesDone * _spec.PulseInterval)
        {
            _pulsesDone++;
            Pulsed?.Invoke(GlobalPosition);
        }
    }
}
