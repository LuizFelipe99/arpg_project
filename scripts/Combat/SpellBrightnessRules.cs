using Godot;

namespace ArpgBase.Combat;

public sealed record SpellBrightnessRules(float MinimumOpacity, float MinimumBrightness)
{
    public Color CreateTint(float brightness)
    {
        var ratio = Mathf.Clamp(brightness, 0f, 1f);
        var light = Mathf.Lerp(MinimumBrightness, 1f, ratio);
        return new Color(light, light, light, Mathf.Lerp(MinimumOpacity, 1f, ratio));
    }
}
