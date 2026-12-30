using ArpgBase.Combat.Visuals;
using ArpgBase.Skills;

namespace ArpgBase.Combat;

public static class ImpactStyles
{
    private static readonly Dictionary<SkillVisual, EffectSheet> SheetsByVisual = new()
    {
        [SkillVisual.Axe] = EffectSheets.Hit,
        [SkillVisual.Blade] = EffectSheets.Hit,
        [SkillVisual.Arrow] = EffectSheets.Sparks,
        [SkillVisual.Shield] = EffectSheets.Sparks,
        [SkillVisual.Soul] = EffectSheets.GhostBurst,
        [SkillVisual.Bone] = EffectSheets.Shards,
        [SkillVisual.Venom] = EffectSheets.Splash
    };

    private static readonly Dictionary<Element, EffectSheet> SheetsByElement = new()
    {
        [Element.Physical] = EffectSheets.Hit,
        [Element.Fire] = EffectSheets.Explosion,
        [Element.Ice] = EffectSheets.Shards,
        [Element.Lightning] = EffectSheets.ElectricBurst,
        [Element.Poison] = EffectSheets.Splash,
        [Element.Death] = EffectSheets.GhostBurst,
        [Element.Arcane] = EffectSheets.ElectricBurst
    };

    public static EffectSheet For(SkillDefinition skill)
    {
        return SheetsByVisual.TryGetValue(skill.Visual, out var sheet)
            ? sheet
            : SheetsByElement.GetValueOrDefault(skill.Element, EffectSheets.Hit);
    }
}
