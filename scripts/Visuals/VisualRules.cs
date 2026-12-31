namespace ArpgBase.Visuals;

public sealed record VisualRules(
    float Exposure,
    float WhitePoint,
    float Contrast,
    float Saturation,
    string ShadowColorHex,
    string MiddleColorHex,
    string HighlightColorHex,
    float VignetteOpacity,
    float GlowIntensity,
    float GlowStrength,
    float GlowThreshold,
    float Emission,
    float CalmGlowIntensity,
    float CalmEmission,
    float SpellLightEnergy,
    float CalmSpellLightEnergy,
    int MaximumSpellLights,
    int MaximumMobileSpellLights);
