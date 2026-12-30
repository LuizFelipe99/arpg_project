using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class BreathPainter : IEffectPainter
{
    private const float HeightRatio = 0.75f;
    private const float LengthRatio = 1.06f;

    private static readonly Vector2 NozzleAnchor = new(0.0f, 0.5f);

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var length = moment.Radius * LengthRatio;
        moment.Place(canvas, Vector2.Zero, moment.Angle, 1f);
        SoftMeshes.DrawGlow(canvas, new Vector2(length * 0.45f, 0f), length * 0.5f, new Color(moment.Palette.Main, 0.2f));
        EffectSheets.Breath.PaintOnce(
            canvas,
            EffectSheet.Anchored(Vector2.Zero, new Vector2(length, length * HeightRatio), NozzleAnchor),
            moment.Progress,
            moment.Palette);
        moment.Release(canvas);
    }
}
