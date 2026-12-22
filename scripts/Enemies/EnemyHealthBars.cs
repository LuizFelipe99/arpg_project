using Godot;

namespace ArpgBase.Enemies;

public partial class EnemyHealthBars : Node2D
{
    private const float BarHeight = 5f;
    private static readonly Color BackgroundColor = new(0f, 0f, 0f, 0.7f);
    private static readonly Color FillColor = new(0.95f, 0.25f, 0.25f);
    private IReadOnlyList<Enemy> _enemies = [];

    public void Display(IReadOnlyList<Enemy> enemies)
    {
        _enemies = enemies;
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var enemy in _enemies)
        {
            if (!enemy.DisplaysHealthBar)
            {
                continue;
            }

            var barWidth = enemy.ShadowRadius * 2f;
            var barPosition = ToLocal(enemy.GlobalPosition) + enemy.HealthBarOffset;
            DrawRect(new Rect2(barPosition, new Vector2(barWidth, BarHeight)), BackgroundColor);
            DrawRect(new Rect2(barPosition, new Vector2(barWidth * Mathf.Max(0f, enemy.HealthRatio), BarHeight)), FillColor);
        }
    }
}
