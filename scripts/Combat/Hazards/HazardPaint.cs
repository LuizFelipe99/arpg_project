using ArpgBase.Combat.Visuals;
using Godot;

namespace ArpgBase.Combat.Hazards;

public static class HazardPaint
{
    private const float TailLength = 3.4f;
    private const float OrbHalo = 2.7f;
    private const float RingPulseSpeed = 9f;
    private const float FlameSpacing = 0.62f;
    private const int FlamesPerSpot = 5;
    private const int JetPuffCount = 9;
    private const float JetPuffsPerSecond = 2.2f;
    private const float WaveLayers = 4f;

    private static readonly ElementPalette Fire = ElementPalette.Ember;

    public static ElementPalette CreatePalette(Color color)
    {
        return new ElementPalette(color.Darkened(0.35f), color, color.Lightened(0.6f));
    }

    public static void DrawOrb(
        CanvasItem canvas, Vector2 position, float radius, Vector2 velocity, float elapsedSeconds, ElementPalette palette)
    {
        var tail = position - velocity.Normalized() * radius * TailLength;
        SoftMeshes.DrawStreak(canvas, tail, position, radius * 1.7f, new Color(palette.Main, 0.55f));
        SoftMeshes.DrawGlow(canvas, position, radius * OrbHalo, new Color(palette.Main, 0.5f));
        canvas.DrawCircle(position, radius + 2f, palette.Edge.Darkened(0.55f), antialiased: true);
        canvas.DrawCircle(position, radius, palette.Main, antialiased: true);
        var shimmer = 0.46f + 0.08f * Mathf.Sin(elapsedSeconds * RingPulseSpeed * 2f);
        canvas.DrawCircle(position, radius * shimmer, palette.Core, antialiased: true);
    }

    public static void DrawWarning(CanvasItem canvas, Vector2 position, float radius, float progress)
    {
        var filledRadius = radius * Mathf.Clamp(progress, 0f, 1f);
        canvas.DrawCircle(position, radius, new Color(HazardField.WarningColor, 0.13f));
        canvas.DrawCircle(position, filledRadius, new Color(HazardField.WarningColor, 0.2f));
        canvas.DrawArc(position, filledRadius, 0f, Mathf.Tau, 48, new Color(HazardField.WarningColor, 0.45f), 2f, true);
        canvas.DrawArc(position, radius, 0f, Mathf.Tau, 48, new Color(0f, 0f, 0f, 0.35f), 6f, true);
        canvas.DrawArc(position, radius, 0f, Mathf.Tau, 48, new Color(HazardField.WarningColor, 0.95f), 3f, true);
    }

    public static void DrawFlames(
        CanvasItem canvas, Vector2 center, float radius, float elapsedSeconds, int seed, float opacity)
    {
        SoftMeshes.DrawGlow(canvas, center, radius * 1.15f, new Color(Fire.Main, 0.45f * opacity));
        for (var flameIndex = 0; flameIndex < FlamesPerSpot; flameIndex++)
        {
            var angle = Mathf.Tau * flameIndex / FlamesPerSpot + seed;
            var foot = center + Vector2.FromAngle(angle) * radius * FlameSpacing * new Vector2(1f, 0.8f);
            var size = Vector2.One * radius * 0.85f;
            EffectSheets.Flame.PaintLoop(
                canvas, EffectSheet.Anchored(foot, size, new Vector2(0.5f, 0.85f)), elapsedSeconds, Fire, opacity, flameIndex * 3 + seed);
        }
    }

    public static void DrawFlameJet(
        CanvasItem canvas, Vector2 origin, float angle, float reach, float halfWidth, float elapsedSeconds)
    {
        var direction = Vector2.FromAngle(angle);
        for (var puffIndex = 0; puffIndex < JetPuffCount; puffIndex++)
        {
            var travel = Mathf.PosMod(elapsedSeconds * JetPuffsPerSecond + (float)puffIndex / JetPuffCount, 1f);
            var distance = reach * travel;
            var size = Mathf.Max(22f, distance * Mathf.Tan(halfWidth) * 1.25f);
            var opacity = Mathf.Min(1f, travel * 6f) * (1f - Mathf.SmoothStep(0.8f, 1f, travel));
            EffectSheets.Fireball.PaintLoop(
                canvas, EffectSheet.Around(origin + direction * distance, size), elapsedSeconds, Fire, opacity, puffIndex);
        }
    }

    public static void DrawWave(CanvasItem canvas, Vector2 origin, float radius, float thickness, Color color)
    {
        for (var layer = 0f; layer < WaveLayers; layer++)
        {
            var layerRadius = Mathf.Max(0f, radius - thickness * layer * 0.6f);
            canvas.DrawArc(
                origin, layerRadius, 0f, Mathf.Tau, 96, new Color(color, 0.55f * (1f - layer / WaveLayers)), thickness, true);
        }

        canvas.DrawArc(origin, radius + thickness * 0.4f, 0f, Mathf.Tau, 96, color.Lightened(0.55f), 4f, true);
    }
}
