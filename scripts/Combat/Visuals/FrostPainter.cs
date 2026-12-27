using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class FrostPainter : IEffectPainter
{
    private const int CrystalCount = 26;
    private const float TravelShare = 0.4f;
    private const float RiseShare = 0.16f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var front = EffectMoment.EaseOut(moment.Progress / TravelShare);
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, moment.Radius * front * 1.05f, new Color(moment.Palette.Edge, 0.38f));
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * front, new Color(moment.Palette.Core, 0.55f));
        for (var crystalIndex = 0; crystalIndex < CrystalCount; crystalIndex++)
        {
            PaintCrystal(canvas, moment, crystalIndex);
        }

        moment.Release(canvas);
    }

    private static void PaintCrystal(CanvasItem canvas, EffectMoment moment, int crystalIndex)
    {
        var position = EffectMoment.Scatter(crystalIndex, CrystalCount, moment.Radius * 0.95f);
        var distanceRatio = position.Length() / moment.Radius;
        var rise = (moment.Progress - TravelShare * distanceRatio * distanceRatio) / RiseShare;
        if (rise <= 0f || distanceRatio < 0.22f)
        {
            return;
        }

        var size = Mathf.Max(0.05f, EffectMoment.Overshoot(rise)) * (0.55f + 0.5f * EffectMoment.Vary(crystalIndex));
        moment.Place(canvas, position, position.X / moment.Radius * 0.6f, size);
        ShapePainter.PaintCrystal(canvas, moment.Palette);
    }
}
