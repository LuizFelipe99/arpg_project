using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Combat.Spells;

public partial class HomingBolt : Node2D
{
    private const float Speed = 620f;
    private const float CoreRadius = 7f;
    private const float TrailLength = 42f;

    private Enemy? _target;
    private Vector2 _destination;
    private ElementPalette _palette;

    public event Action<Vector2, Enemy?>? Arrived;

    public void Initialize(Vector2 origin, Vector2 destination, Enemy? target, ElementPalette palette)
    {
        Position = origin;
        _destination = destination;
        _target = target;
        _palette = palette;
        Rotation = origin.AngleToPoint(destination);
    }

    public override void _PhysicsProcess(double delta)
    {
        var livingTarget = FindLivingTarget();
        _destination = livingTarget?.Center ?? _destination;
        Rotation = Position.AngleToPoint(_destination);
        Position = Position.MoveToward(_destination, Speed * (float)delta);
        if (!Position.IsEqualApprox(_destination))
        {
            return;
        }

        Arrived?.Invoke(Position, livingTarget);
        QueueFree();
    }

    public override void _Draw()
    {
        var tailColor = new Color(_palette.Main, 0f);
        DrawPolygon(
            [new Vector2(0f, -CoreRadius), new Vector2(0f, CoreRadius), new Vector2(-TrailLength, 0f)],
            [_palette.Main, _palette.Main, tailColor]);
        DrawCircle(Vector2.Zero, CoreRadius * 1.5f, _palette.Edge);
        DrawCircle(Vector2.Zero, CoreRadius, _palette.Main);
        DrawCircle(Vector2.Zero, CoreRadius * 0.5f, _palette.Core);
    }

    private Enemy? FindLivingTarget()
    {
        return _target is not null && IsInstanceValid(_target) && _target.IsAlive ? _target : null;
    }
}
