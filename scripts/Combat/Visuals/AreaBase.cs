using Godot;

namespace ArpgBase.Combat.Visuals;

public static class AreaBase
{
    private const float GrowSeconds = 0.35f;

    public static float FindRadius(EffectMoment moment)
    {
        return moment.Radius * Mathf.Lerp(0.6f, 1f, EffectMoment.EaseOut(moment.ActiveSeconds / GrowSeconds));
    }

    public static void Paint(CanvasItem canvas, EffectMoment moment, float strength = 1f)
    {
        if (moment.ActiveSeconds <= 0f)
        {
            return;
        }

        var radius = FindRadius(moment);
        SoftMeshes.DrawGlow(canvas, Vector2.Zero, radius * 1.1f, new Color(moment.Palette.Edge, 0.3f * strength));
        SoftMeshes.DrawRing(canvas, Vector2.Zero, radius * 1.03f, new Color(moment.Palette.Main, 0.4f * strength));
    }
}
