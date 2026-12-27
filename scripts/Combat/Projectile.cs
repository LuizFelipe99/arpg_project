using ArpgBase.Combat.Visuals;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Combat;

public partial class Projectile : Area2D
{
    private const float CoreRadius = 5f;

    private readonly HashSet<Enemy> _piercedEnemies = [];

    private ProjectileSpec _spec;
    private float _remainingSeconds;
    private bool _isSpent;
    private float _elapsedSeconds;
    private IEffectPainter _painter = null!;

    public event Action<Vector2, Enemy?>? Impacted;
    public event Action<Vector2>? Expired;

    public void Initialize(ProjectileSpec spec)
    {
        _spec = spec;
        _remainingSeconds = spec.LifetimeSeconds;
        _painter = spec.Look == ProjectileLook.Arrow
            ? SpellPainters.ForArrow(spec.IsInfused)
            : SpellPainters.ForMissile(spec.Visual, spec.Element);
        Position = spec.Origin;
        Rotation = spec.Direction.Angle();
        BodyEntered += _ => Impact(null);
        AreaEntered += HandleAreaEntered;
    }

    public void Ignore(Enemy? enemy)
    {
        if (enemy is null)
        {
            return;
        }

        _piercedEnemies.Add(enemy);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_isSpent)
        {
            return;
        }

        Position += _spec.Direction * _spec.Speed * (float)delta;
        _remainingSeconds -= (float)delta;
        if (_remainingSeconds > 0f)
        {
            return;
        }

        _isSpent = true;
        Expired?.Invoke(GlobalPosition);
        QueueFree();
    }

    public override void _Process(double delta)
    {
        _elapsedSeconds += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        _painter.Paint(this, new EffectMoment(CoreRadius * _spec.VisualScale, _spec.Palette, _elapsedSeconds));
    }

    private void HandleAreaEntered(Area2D area)
    {
        if (area.GetParent() is not Enemy { IsAlive: true } enemy)
        {
            return;
        }

        if (!_spec.IsPiercing)
        {
            Impact(enemy);
            return;
        }

        if (_isSpent || !_piercedEnemies.Add(enemy))
        {
            return;
        }

        Impacted?.Invoke(GlobalPosition, enemy);
    }

    private void Impact(Enemy? enemy)
    {
        if (_isSpent)
        {
            return;
        }

        _isSpent = true;
        Impacted?.Invoke(GlobalPosition, enemy);
        QueueFree();
    }
}
