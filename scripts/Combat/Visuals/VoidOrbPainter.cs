using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class VoidOrbPainter : OrbPainter
{
    private const int MoteCount = 12;
    private const float CoreRadius = 26f;
    private const float AbyssShare = 0.32f;

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, CoreRadius * 3.4f, new Color(moment.Palette.Edge, 0.5f));
        for (var moteIndex = 0; moteIndex < MoteCount; moteIndex++)
        {
            var life = moment.Cycle(moteIndex, 0.5f);
            var direction = Vector2.FromAngle(moteIndex * 2.4f + life * 2f);
            var distance = Mathf.Lerp(moment.Radius * 0.75f, CoreRadius, life);
            SoftMeshes.DrawStreak(
                canvas,
                direction * (distance + 16f),
                direction.Rotated(0.12f) * distance,
                5f,
                new Color(moment.Palette.Main, 0.75f * Mathf.Sin(life * Mathf.Pi)));
        }

        EffectSheets.Void.PaintLoop(
            canvas, EffectSheet.Around(Vector2.Zero, CoreRadius / AbyssShare), moment.ElapsedSeconds, moment.Palette);
    }
}
