using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class OrbMissilePainter : IEffectPainter
{
    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var radius = moment.Radius;
        SoftMeshes.DrawStreak(canvas, new Vector2(-radius * 10f, 0f), new Vector2(radius, 0f), radius * 3f, new Color(moment.Palette.Main, 0.7f));
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 4f, new Color(moment.Palette.Main, 0.35f));
        EffectSheets.Plasma.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, radius * 2.7f), moment.ElapsedSeconds, moment.Palette);
        EffectSheets.Arcs.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, radius * 3.7f), moment.ElapsedSeconds, moment.Palette, 0.8f);
    }
}

public sealed class CometPainter(EffectSheet sheet, float heightRatio) : IEffectPainter
{
    private static readonly Vector2 HeadAnchor = new(0.8f, 0.5f);

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var height = moment.Radius * heightRatio;
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, moment.Radius * 4.5f, new Color(moment.Palette.Main, 0.3f));
        sheet.PaintLoop(
            canvas,
            EffectSheet.Anchored(Vector2.Zero, new Vector2(height * 2f, height), HeadAnchor),
            moment.ElapsedSeconds,
            moment.Palette);
    }
}

public sealed class IceMissilePainter : IEffectPainter
{
    private const float LengthRatio = 23f;

    private static readonly Vector2 LanceAnchor = new(0.72f, 0.5f);

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var length = moment.Radius * LengthRatio;
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, moment.Radius * 5f, new Color(moment.Palette.Main, 0.32f));
        EffectSheets.IceLance.PaintLoop(
            canvas,
            EffectSheet.Anchored(Vector2.Zero, new Vector2(length, length * 0.5f), LanceAnchor),
            moment.ElapsedSeconds,
            moment.Palette);
    }
}

public sealed class ShieldMissilePainter : IEffectPainter
{
    private const float TurnsPerSecond = 1.8f;
    private const float ReferenceRadius = 9f;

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
