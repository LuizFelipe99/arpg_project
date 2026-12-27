using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class DuelCirclePainter : IEffectPainter
{
    private const int SwordCount = 8;
    private const int CutCount = 3;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        AreaBase.Paint(canvas, moment, 0.9f);
        var radius = AreaBase.FindRadius(moment);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, radius * 0.7f, new Color(moment.Palette.Main, 0.25f));
        for (var cutIndex = 0; cutIndex < CutCount; cutIndex++)
        {
            var angle = moment.ElapsedSeconds * 3.2f + Mathf.Tau * cutIndex / CutCount;
            var reach = radius * (0.5f + 0.16f * cutIndex);
            SoftMeshes.DrawRibbon(canvas, reach, angle, new Color(moment.Palette.Core, 0.4f));
        }

        for (var swordIndex = 0; swordIndex < SwordCount; swordIndex++)
        {
            var angle = Mathf.Tau * swordIndex / SwordCount + moment.ElapsedSeconds * 0.25f;
            moment.Place(canvas, Vector2.FromAngle(angle) * radius * 0.94f, angle + Mathf.Pi, 0.85f);
            ShapePainter.PaintDagger(canvas);
        }

        moment.Release(canvas);
    }
}
