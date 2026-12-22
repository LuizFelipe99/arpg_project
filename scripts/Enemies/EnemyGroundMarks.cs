using ArpgBase.Core;
using Godot;

namespace ArpgBase.Enemies;

public partial class EnemyGroundMarks : Node2D
{
    private const float ShadowFlattening = 0.45f;
    private const float EliteRingGap = 5f;
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.4f);
    private static readonly Color EliteRingColor = new(1f, 0.78f, 0.35f);
    private IReadOnlyList<Enemy> _enemies = [];

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public void Display(IReadOnlyList<Enemy> enemies)
    {
        _enemies = enemies;
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var enemy in _enemies)
        {
            DrawFlattenedDisc(ShapeTextures.Disc, enemy, enemy.ShadowRadius, ShadowColor);
        }

        foreach (var enemy in _enemies)
        {
            if (!enemy.IsElite)
            {
                continue;
            }

            DrawFlattenedDisc(ShapeTextures.Ring, enemy, enemy.ShadowRadius + EliteRingGap, EliteRingColor);
        }
    }

    private void DrawFlattenedDisc(Texture2D texture, Enemy enemy, float radius, Color color)
    {
        var center = ToLocal(enemy.GlobalPosition);
        var size = new Vector2(radius * 2f, radius * 2f * ShadowFlattening);
        DrawTextureRect(texture, new Rect2(center - size / 2f, size), false, color);
    }
}
