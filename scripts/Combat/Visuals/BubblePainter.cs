using Godot;

namespace ArpgBase.Combat.Visuals;

public static class BubblePainter
{
    public static void Paint(CanvasItem canvas, EffectMoment moment, int count, float spread)
    {
        for (var bubbleIndex = 0; bubbleIndex < count; bubbleIndex++)
        {
            var life = moment.Cycle(bubbleIndex, 0.6f);
            var position = EffectMoment.Scatter(bubbleIndex, count, spread) + Vector2.Up * life * 24f;
            var size = Mathf.Lerp(1.5f, 5.5f, life) * (0.7f + 0.6f * EffectMoment.Vary(bubbleIndex));
            var opacity = Mathf.Sin(life * Mathf.Pi);
            canvas.DrawCircle(position, size, new Color(moment.Palette.Main, 0.45f * opacity));
            canvas.DrawCircle(position + new Vector2(-0.3f, -0.3f) * size, size * 0.35f, new Color(moment.Palette.Core, 0.8f * opacity));
        }
    }
}
