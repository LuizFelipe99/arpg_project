using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class StabPainter : IEffectPainter
{
    private const float ReachShare = 0.32f;
    private const float SideAngle = 0.3f;

    public void Paint(CanvasItem canvas, EffectMoment moment)
    {
        var reach = EffectMoment.EaseOut(moment.Progress / ReachShare);
        var direction = Vector2.FromAngle(moment.Angle);
        foreach (var side in new[] { -1f, 1f })
        {
            var sideDirection = direction.Rotated(side * SideAngle);
            SoftMeshes.DrawStreak(
                canvas,
                sideDirection * moment.Radius * 0.25f,
                sideDirection * moment.Radius * 0.78f * reach,
                12f,
                new Color(moment.Palette.Main, 0.45f));
        }

        var tail = direction * moment.Radius * 0.12f;
        var head = direction * moment.Radius * 1.02f * reach;
        SoftMeshes.DrawStreak(canvas, tail, head, 40f, new Color(moment.Palette.Main, 0.6f));
        SoftMeshes.DrawStreak(canvas, tail, head, 15f, new Color(moment.Palette.Core, 0.95f));
        SoftMeshes.DrawGlow(canvas, head, 22f, new Color(moment.Palette.Core, 0.45f));
    }
}
