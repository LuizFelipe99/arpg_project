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

    public event Action<Vector2, Enemy?>? Impacted;
    public event Action<Vector2>? Expired;

    public void Initialize(ProjectileSpec spec)
    {
        _spec = spec;
        _remainingSeconds = spec.LifetimeSeconds;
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

    public override void _Draw()
    {
        if (_spec.Look == ProjectileLook.Arrow)
        {
            ArrowPainter.Paint(this, _spec);
            return;
        }

        var coreRadius = CoreRadius * _spec.VisualScale;
        var palette = _spec.Palette;
        var trailColor = new Color(palette.Main, 0.7f);
        DrawPolygon(
            [new Vector2(0f, -coreRadius), new Vector2(0f, coreRadius), new Vector2(-coreRadius * 8f, 0f)],
            [trailColor, trailColor, new Color(palette.Edge, 0f)]);
        DrawCircle(Vector2.Zero, coreRadius * 2.6f, new Color(palette.Main, 0.2f));
        DrawCircle(Vector2.Zero, coreRadius * 1.45f, palette.Edge);
        DrawCircle(Vector2.Zero, coreRadius, palette.Main);
        DrawCircle(Vector2.Zero, coreRadius * 0.55f, palette.Core);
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
