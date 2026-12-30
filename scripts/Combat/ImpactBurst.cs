using ArpgBase.Combat.Visuals;
using Godot;

namespace ArpgBase.Combat;

public partial class ImpactBurst : Node2D
{
    private const float Seconds = 0.46f;
    private const float MinimumHalfSize = 32f;
    private const float MaximumHalfSize = 88f;
    private const float RadiusCoverage = 0.85f;

    private EffectSheet _sheet = null!;
    private ElementPalette _palette;
    private float _halfSize;
    private float _elapsedSeconds;

    public void Initialize(EffectSheet sheet, ElementPalette palette, Vector2 position, float radius, float opacity)
    {
        _sheet = sheet;
        _palette = palette;
        _halfSize = Math.Clamp(radius * RadiusCoverage, MinimumHalfSize, MaximumHalfSize);
        Position = position;
        UseParentMaterial = true;
        Modulate = new Color(1f, 1f, 1f, opacity);
    }

    public override void _Process(double delta)
    {
        _elapsedSeconds += (float)delta;
        if (_elapsedSeconds >= Seconds)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        _sheet.PaintOnce(this, EffectSheet.Around(Vector2.Zero, _halfSize), _elapsedSeconds / Seconds, _palette);
    }
}
