using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class FrostPainter : IEffectPainter
{
    private const int CrystalCount = 17;
    private const int VariantCount = 4;
    private const float TravelShare = 0.4f;
    private const float RiseShare = 0.16f;

    private static readonly Vector2 CrystalSize = new(47f, 72f);
    private static readonly Vector2 BaseAnchor = new(0.5f, 0.84f);

    private static readonly (int Index, Vector2 Position)[] Crystals = Enumerable.Range(0, CrystalCount)
        .Select(crystalIndex => (Index: crystalIndex, Position: EffectMoment.Scatter(crystalIndex, CrystalCount, 0.9f)))
        .Where(crystal => crystal.Position.Length() > 0.2f)
        .OrderBy(crystal => crystal.Position.Y)
        .ToArray();

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var front = EffectMoment.EaseOut(moment.Progress / TravelShare);
        var ground = EffectSheet.Around(Vector2.Zero, moment.Radius * front * 1.08f);
        EffectSheets.FrostGround.PaintFrame(canvas, ground, 0, moment.Palette, 0.85f);
        EffectSheets.Mist.PaintLoop(canvas, ground, moment.ElapsedSeconds, moment.Palette, 0.3f);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, moment.Radius * front, new Color(moment.Palette.Core, 0.6f));
        foreach (var (index, position) in Crystals)
        {
            PaintCrystal(canvas, moment, index, position);
        }

        moment.Release(canvas);
    }

    private static void PaintCrystal(CanvasItem canvas, EffectMoment moment, int index, Vector2 position)
    {
        var distanceRatio = position.Length();
        var rise = (moment.Progress - TravelShare * distanceRatio * distanceRatio) / RiseShare;
        if (rise <= 0f)
        {
            return;
        }

        var size = Mathf.Max(0.05f, EffectMoment.Overshoot(rise)) * (0.55f + 0.5f * EffectMoment.Vary(index));
        moment.Place(canvas, position * moment.Radius, position.X * 0.5f, size);
        EffectSheets.Crystals.PaintFrame(
            canvas, EffectSheet.Anchored(Vector2.Zero, CrystalSize, BaseAnchor), index % VariantCount, moment.Palette);
    }
}
