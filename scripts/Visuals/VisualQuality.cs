using ArpgBase.Core;
using ArpgBase.Mobile;

namespace ArpgBase.Visuals;

public static class VisualQuality
{
    public static bool IsEnhanced => GameSettings.EnhancesVisuals;
    public static bool UsesHighDynamicRange => IsEnhanced && !MobilePlatform.IsActive;

    public static float FindEmission(VisualRules rules)
    {
        if (!UsesHighDynamicRange)
        {
            return 1f;
        }

        return GameSettings.ReducesFlashes ? rules.CalmEmission : rules.Emission;
    }

    public static int FindSpellLightLimit(VisualRules rules)
    {
        if (!IsEnhanced)
        {
            return 0;
        }

        return MobilePlatform.IsActive ? rules.MaximumMobileSpellLights : rules.MaximumSpellLights;
    }

    public static float FindSpellLightEnergy(VisualRules rules)
    {
        return GameSettings.ReducesFlashes ? rules.CalmSpellLightEnergy : rules.SpellLightEnergy;
    }
}
