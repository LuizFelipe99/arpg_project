using Godot;

namespace ArpgBase.Combat.Visuals;

public static class PuffPainter
{
    private const int VariantCount = 4;

    public static readonly ElementPalette Dust = new(
        new Color(0.66f, 0.58f, 0.47f), new Color(0.9f, 0.84f, 0.73f), new Color(0.9f, 0.84f, 0.74f));

    public static void Paint(CanvasItem canvas, Vector2 position, float halfSize, int index, float opacity)
    {
        EffectSheets.Puff.PaintFrame(canvas, EffectSheet.Around(position, halfSize), index % VariantCount, Dust, opacity);
    }

    public static void PaintRing(CanvasItem canvas, float radius, float progress, int count, float opacity)
    {
        var spread = EffectMoment.EaseOut(progress);
        for (var puffIndex = 0; puffIndex < count; puffIndex++)
        {
            var angle = Mathf.Tau * puffIndex / count + EffectMoment.Vary(puffIndex) * 0.5f;
            var reach = radius * (0.55f + 0.4f * EffectMoment.Vary(puffIndex + 4)) * spread;
            var position = Vector2.FromAngle(angle) * reach + Vector2.Up * 12f * spread;
            Paint(canvas, position, 13f + 15f * spread, puffIndex, opacity * (1f - 0.6f * progress));
        }
    }
}
