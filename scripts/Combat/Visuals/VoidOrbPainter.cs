using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class VoidOrbPainter : OrbPainter
{
    private const int SwirlCount = 4;
    private const int MoteCount = 12;
    private const float CoreRadius = 24f;

    private static readonly Color Abyss = new(0.03f, 0.01f, 0.06f);

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, CoreRadius * 3f, new Color(moment.Palette.Edge, 0.55f));
        for (var swirlIndex = 0; swirlIndex < SwirlCount; swirlIndex++)
        {
            var angle = moment.ElapsedSeconds * 2.2f + Mathf.Tau * swirlIndex / SwirlCount;
            SoftMeshes.DrawRibbon(canvas, CoreRadius * 2.1f, angle, new Color(moment.Palette.Main, 0.55f));
        }

        for (var moteIndex = 0; moteIndex < MoteCount; moteIndex++)
        {
            var life = moment.Cycle(moteIndex, 0.5f);
            var angle = moteIndex * 2.4f + life * 2f;
            var position = Vector2.FromAngle(angle) * Mathf.Lerp(moment.Radius * 0.7f, CoreRadius, life);
            canvas.DrawCircle(position, 3f * (1f - life * 0.6f), new Color(moment.Palette.Main, 0.7f * Mathf.Sin(life * Mathf.Pi)));
        }

        canvas.DrawCircle(Vector2.Zero, CoreRadius * 1.08f, moment.Palette.Main);
        canvas.DrawCircle(Vector2.Zero, CoreRadius, Abyss);
        SoftMeshes.DrawRing(canvas, Vector2.Zero, CoreRadius * 1.35f, new Color(moment.Palette.Core, 0.5f));
    }
}
