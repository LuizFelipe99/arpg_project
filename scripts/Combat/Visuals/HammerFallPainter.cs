using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class HammerFallPainter : IEffectPainter
{
    private const int DustCount = 8;
    private const float FallShare = 0.3f;
    private const float FallHeight = 130f;
    private const float RaisedAngle = 1.3f;
    private const float HeadHeight = 8f;
    private const float Scale = 0.95f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var fall = Mathf.Min(1f, moment.Progress / FallShare);
        var height = FallHeight * (1f - fall * fall);
        SoftMeshes.DrawStreak(
            canvas, Vector2.Up * (height + 110f), Vector2.Up * height, 34f, new Color(moment.Palette.Main, 0.4f));
        if (fall >= 1f)
        {
            var spread = EffectMoment.EaseOut((moment.Progress - FallShare) / (1f - FallShare));
            SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * spread, new Color(moment.Palette.Main, 0.55f));
            PuffPainter.PaintRing(canvas, moment.Radius, spread, DustCount, 0.7f);
            EffectSheets.Sparks.PaintOnce(canvas, EffectSheet.Around(Vector2.Zero, moment.Radius), spread, moment.Palette);
        }

        moment.Place(canvas, Vector2.Up * (height + HeadHeight), RaisedAngle * (1f - fall * fall), Scale);
        ShapePainter.PaintHammer(canvas, Fade(moment.Palette));
        moment.Release(canvas);
    }

    private static ElementPalette Fade(ElementPalette palette)
    {
        return new ElementPalette(
            new Color(palette.Edge, 0.7f), new Color(palette.Main, 0.6f), new Color(palette.Core, 0.6f));
    }
}
