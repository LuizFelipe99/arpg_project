using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class SunPainter : OrbPainter
{
    private const int TongueCount = 11;
    private const float CoreRadius = 25f;

    private static readonly Vector2[] Tongue = [new(0f, -10f), new(16f, -5f), new(34f, 0f), new(16f, 5f), new(0f, 10f)];

    protected override void PaintOrb(CanvasItem canvas, EffectMoment moment)
    {
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, CoreRadius * 3.4f, new Color(moment.Palette.Main, 0.32f));
        for (var tongueIndex = 0; tongueIndex < TongueCount; tongueIndex++)
        {
            var angle = Mathf.Tau * tongueIndex / TongueCount + moment.ElapsedSeconds * 0.6f;
            var size = 0.75f + 0.25f * Mathf.Sin(moment.ElapsedSeconds * 3f + tongueIndex * 1.9f);
            var position = Vector2.FromAngle(angle) * CoreRadius * 0.75f;
            PolygonMeshCache.Draw(canvas, Tongue, position, angle, size, new Color(moment.Palette.Edge, 0.4f));
            PolygonMeshCache.Draw(canvas, Tongue, position, angle, size * 0.62f, new Color(moment.Palette.Main, 0.65f));
        }

        PaintSphere(canvas, CoreRadius + Mathf.Sin(moment.ElapsedSeconds * 2.5f), moment.Palette);
    }
}
