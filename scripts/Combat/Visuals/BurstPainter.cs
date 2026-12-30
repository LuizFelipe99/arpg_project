using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class BurstPainter(EffectSheet sheet, ElementPalette? fixedPalette = null) : IEffectPainter
{
    private const float SheetReach = 1.08f;
    private const float SheetOpacity = 0.85f;
    private const float RingOpacity = 0.4f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var palette = fixedPalette ?? moment.Palette;
        var spread = EffectMoment.EaseOut(moment.Progress * 1.15f);
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, moment.Radius * spread, new Color(palette.Edge, 0.22f));
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(palette.Main, RingOpacity));
        sheet.PaintOnce(canvas, EffectSheet.Around(Vector2.Zero, moment.Radius * SheetReach), moment.Progress, palette, SheetOpacity);
    }
}
