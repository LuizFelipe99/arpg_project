using ArpgBase.Combat.Visuals;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Combat.Spells;

public partial class HomingBolt : Node2D
{
    private const float Speed = 620f;
    private const float CoreRadius = 6f;

    private Enemy? _target;
    private Vector2 _destination;
    private ElementPalette _palette;
    private IEffectPainter _painter = null!;
    private float _elapsedSeconds;

    public event Action<Vector2, Enemy?>? Arrived;

    public void Initialize(Vector2 origin, Vector2 destination, Enemy? target, SkillCast cast)
    {
        Position = origin;
        _destination = destination;
        _target = target;
        _palette = SpellToolkit.GetPalette(cast);
        _painter = SpellPainters.ForMissile(cast.Profile.Skill.Visual, cast.Profile.Skill.Element);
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

    public override void _Process(double delta)
    {
        _elapsedSeconds += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        _painter.Paint(this, new EffectMoment(CoreRadius, _palette, _elapsedSeconds));
    }

    private Enemy? FindLivingTarget()
    {
        return _target is not null && IsInstanceValid(_target) && _target.IsAlive ? _target : null;
    }
}
