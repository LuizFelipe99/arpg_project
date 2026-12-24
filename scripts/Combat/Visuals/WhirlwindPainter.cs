using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class WhirlwindPainter : IEffectPainter
{
    private const int AxeCount = 2;
    private const float AxeScale = 1.6f;
    private const float AxeOrbit = 0.55f;
    private const int DustCount = 10;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        PaintDust(canvas, moment);
        for (var axeIndex = 0; axeIndex < AxeCount; axeIndex++)
        {
            var orbitAngle = moment.Angle + Mathf.Tau * (axeIndex + 0.5f) / AxeCount;
            SoftMeshes.DrawRibbon(canvas, moment.Radius * 0.7f, orbitAngle, new Color(moment.Palette.Core, 0.42f));
            SoftMeshes.DrawRibbon(canvas, moment.Radius * 0.98f, orbitAngle - 0.5f, new Color(moment.Palette.Main, 0.32f));
            SoftMeshes.DrawRibbon(canvas, moment.Radius * 0.42f, orbitAngle - 0.9f, new Color(moment.Palette.Core, 0.2f));
            moment.Place(canvas, Vector2.FromAngle(orbitAngle) * moment.Radius * AxeOrbit, orbitAngle + Mathf.Pi / 2f, 1f);
            WeaponPainter.PaintAxe(canvas, AxeScale);
            moment.Release(canvas);
        }
    }

    private static void PaintDust(CanvasItem canvas, EffectMoment moment)
    {
        for (var dustIndex = 0; dustIndex < DustCount; dustIndex++)
        {
            var life = moment.Cycle(dustIndex, 0.9f);
            var angle = moment.ElapsedSeconds * 4.5f + dustIndex * 2.4f;
            var position = Vector2.FromAngle(angle) * moment.Radius * Mathf.Lerp(0.4f, 0.95f, life);
            SoftMeshes.DrawGlow(
                canvas, position, 10f + 12f * life, new Color(0.75f, 0.7f, 0.6f, 0.22f * Mathf.Sin(life * Mathf.Pi)));
        }
    }
}
