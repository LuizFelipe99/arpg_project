using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class OrbMissilePainter : IEffectPainter
{
    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var radius = moment.Radius;
        SoftMeshes.DrawStreak(canvas, new Vector2(-radius * 8f, 0f), Vector2.Zero, radius * 2f, new Color(moment.Palette.Main, 0.7f));
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 3f, new Color(moment.Palette.Main, 0.4f));
        canvas.DrawCircle(Vector2.Zero, radius * 1.35f, moment.Palette.Edge);
        canvas.DrawCircle(Vector2.Zero, radius, moment.Palette.Main);
        canvas.DrawCircle(new Vector2(radius * 0.15f, -radius * 0.15f), radius * 0.55f, moment.Palette.Core);
    }
}

public sealed class FireMissilePainter : IEffectPainter
{
    private const int TailCount = 9;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var radius = moment.Radius;
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 4f, new Color(moment.Palette.Main, 0.3f));
        for (var tailIndex = TailCount - 1; tailIndex >= 0; tailIndex--)
        {
            var ratio = (float)tailIndex / TailCount;
            var sway = Mathf.Sin(moment.ElapsedSeconds * 13f - tailIndex * 0.9f) * radius * 0.55f * ratio;
            var position = new Vector2(-radius * 7.5f * ratio, sway);
            var color = moment.Palette.Main.Lerp(moment.Palette.Edge, ratio);
            SoftMeshes.DrawGlow(canvas, position, radius * Mathf.Lerp(2.1f, 0.8f, ratio), new Color(color, 0.8f * (1f - ratio)));
        }

        canvas.DrawCircle(Vector2.Zero, radius * 1.25f, moment.Palette.Edge);
        canvas.DrawCircle(new Vector2(radius * 0.1f, 0f), radius, moment.Palette.Main);
        canvas.DrawCircle(new Vector2(radius * 0.3f, 0f), radius * 0.58f, moment.Palette.Core);
    }
}

public sealed class IceMissilePainter : IEffectPainter
{
    private const int SparkleCount = 6;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var scale = moment.Radius / 6f;
        SoftMeshes.DrawStreak(canvas, new Vector2(-78f, 0f) * scale, Vector2.Zero, 18f * scale, new Color(moment.Palette.Main, 0.55f));
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, 26f * scale, new Color(moment.Palette.Main, 0.35f));
        for (var sparkleIndex = 0; sparkleIndex < SparkleCount; sparkleIndex++)
        {
            var life = moment.Cycle(sparkleIndex, 1.6f);
            var height = (EffectMoment.Vary(sparkleIndex) * 2f - 1f) * 10f * (0.4f + life);
            var position = new Vector2(-12f - 58f * life, height) * scale;
            canvas.DrawCircle(position, 2.2f * scale * (1f - life), moment.Palette.Core);
        }

        moment.Place(canvas, Vector2.Zero, 0f, scale);
        ShapePainter.PaintShard(canvas, moment.Palette);
        moment.Release(canvas);
    }
}

public sealed class SoulMissilePainter : IEffectPainter
{
    private const int TailCount = 10;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var radius = moment.Radius;
        for (var tailIndex = TailCount - 1; tailIndex > 0; tailIndex--)
        {
            var ratio = (float)tailIndex / TailCount;
            var wave = Mathf.Sin(moment.ElapsedSeconds * 10f - tailIndex * 0.75f) * radius * 1.3f * ratio;
            var position = new Vector2(-radius * 8f * ratio, wave);
            SoftMeshes.DrawGlow(
                canvas, position, radius * Mathf.Lerp(1.9f, 0.6f, ratio), new Color(moment.Palette.Main, 0.65f * (1f - ratio)));
        }

        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 3f, new Color(moment.Palette.Edge, 0.6f));
        canvas.DrawCircle(Vector2.Zero, radius * 1.3f, moment.Palette.Edge);
        canvas.DrawCircle(Vector2.Zero, radius * 1.05f, moment.Palette.Main);
        foreach (var side in new[] { -1f, 1f })
        {
            canvas.DrawCircle(new Vector2(radius * 0.4f, side * radius * 0.42f), radius * 0.24f, moment.Palette.Core);
        }
    }
}

public sealed class VenomMissilePainter : IEffectPainter
{
    private const int DropCount = 7;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var radius = moment.Radius;
        SoftMeshes.DrawStreak(canvas, new Vector2(-radius * 7f, 0f), Vector2.Zero, radius * 2f, new Color(moment.Palette.Main, 0.6f));
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 2.8f, new Color(moment.Palette.Main, 0.35f));
        for (var dropIndex = 0; dropIndex < DropCount; dropIndex++)
        {
            var life = moment.Cycle(dropIndex, 1.3f);
            var height = (EffectMoment.Vary(dropIndex) * 2f - 1f) * radius * 1.2f * life;
            canvas.DrawCircle(
                new Vector2(-radius * (1f + 6f * life), height), radius * 0.42f * (1f - life), moment.Palette.Main);
        }

        var wobble = 1f + 0.08f * Mathf.Sin(moment.ElapsedSeconds * 14f);
        canvas.DrawCircle(Vector2.Zero, radius * 1.25f * wobble, moment.Palette.Edge);
        canvas.DrawCircle(Vector2.Zero, radius * wobble, moment.Palette.Main);
        canvas.DrawCircle(new Vector2(radius * 0.25f, -radius * 0.3f), radius * 0.38f, moment.Palette.Core);
    }
}

public sealed class ShieldMissilePainter : IEffectPainter
{
    private const float TurnsPerSecond = 1.8f;
    private const float ReferenceRadius = 6f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var scale = Mathf.Max(0.8f, moment.Radius / ReferenceRadius);
        SoftMeshes.DrawStreak(canvas, new Vector2(-92f, 0f) * scale, Vector2.Zero, 34f * scale, new Color(moment.Palette.Main, 0.45f));
        moment.Place(canvas, Vector2.Zero, moment.ElapsedSeconds * TurnsPerSecond * Mathf.Tau, scale);
        ShapePainter.PaintShield(canvas);
        moment.Release(canvas);
    }
}

public sealed class BladeMissilePainter : IEffectPainter
{
    private const float ReferenceRadius = 6f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var scale = Mathf.Max(0.8f, moment.Radius / ReferenceRadius);
        SoftMeshes.DrawStreak(canvas, new Vector2(-88f, 0f) * scale, Vector2.Zero, 13f * scale, new Color(moment.Palette.Core, 0.55f));
        moment.Place(canvas, Vector2.Zero, 0f, scale);
        ShapePainter.PaintDagger(canvas);
        moment.Release(canvas);
    }
}

public sealed class AxeMissilePainter : IEffectPainter
{
    private const float TurnsPerSecond = 2.6f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        SoftMeshes.DrawStreak(canvas, new Vector2(-96f, 0f), Vector2.Zero, 30f, new Color(moment.Palette.Core, 0.32f));
        moment.Place(canvas, Vector2.Zero, moment.ElapsedSeconds * TurnsPerSecond * Mathf.Tau, 1f);
        WeaponPainter.PaintAxe(canvas, 1.5f);
        moment.Release(canvas);
    }
}

public sealed class ArrowMissilePainter(bool isInfused) : IEffectPainter
{
    private const float ReferenceRadius = 5f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var scale = moment.Radius / ReferenceRadius;
        var color = isInfused ? moment.Palette.Main : Colors.White;
        SoftMeshes.DrawStreak(canvas, new Vector2(-62f, 0f) * scale, Vector2.Zero, 7f * scale, new Color(color, 0.4f));
        ArrowPainter.Paint(canvas, scale, moment.Palette, isInfused);
    }
}
