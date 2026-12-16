using ArpgBase.Skills;

namespace ArpgBase.Combat;

public static class ImpactStyles
{
    private static readonly Dictionary<SkillVisual, string> StylesByVisual = new()
    {
        [SkillVisual.Axe] = "slash",
        [SkillVisual.Blade] = "slash",
        [SkillVisual.Arrow] = "arrow",
        [SkillVisual.Shield] = "shield",
        [SkillVisual.Soul] = "soul",
        [SkillVisual.Bone] = "bone",
        [SkillVisual.Venom] = "venom"
    };

    private static readonly Dictionary<Element, string> StylesByElement = new()
    {
        [Element.Physical] = "slash",
        [Element.Fire] = "fire",
        [Element.Ice] = "frost",
        [Element.Lightning] = "storm",
        [Element.Poison] = "venom",
        [Element.Death] = "soul",
        [Element.Arcane] = "storm"
    };

    public static string For(SkillDefinition skill)
    {
        return StylesByVisual.TryGetValue(skill.Visual, out var style)
            ? style
            : StylesByElement.GetValueOrDefault(skill.Element, "slash");
    }
}
