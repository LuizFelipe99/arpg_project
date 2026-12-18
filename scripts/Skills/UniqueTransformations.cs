using ArpgBase.Items;

namespace ArpgBase.Skills;

public static class UniqueTransformations
{
    public static IReadOnlyList<ActiveTransformation> Merge(
        IReadOnlyList<ActiveTransformation> augmentTransformations,
        IEnumerable<UniqueEffect> uniqueEffects)
    {
        var merged = augmentTransformations.ToList();
        foreach (var effect in uniqueEffects)
        {
            if (effect.Transformation is not { } kind)
            {
                continue;
            }

            var uniqueTransformation = new ActiveTransformation(
                kind,
                (int)Sum(effect, SkillModifier.TransformationCount),
                Sum(effect, SkillModifier.TransformationPower));
            var existingIndex = merged.FindIndex(transformation => transformation.Kind == kind);
            if (existingIndex < 0)
            {
                merged.Add(uniqueTransformation);
                continue;
            }

            var existing = merged[existingIndex];
            merged[existingIndex] = existing with
            {
                Count = existing.Count + uniqueTransformation.Count,
                Power = existing.Power + uniqueTransformation.Power
            };
        }

        return merged;
    }

    public static IEnumerable<UniqueModifier> FindGeneralModifiers(UniqueEffect effect)
    {
        return effect.Transformation is null
            ? effect.Modifiers
            : effect.Modifiers.Where(modifier =>
                modifier.Modifier is not (SkillModifier.TransformationCount or SkillModifier.TransformationPower));
    }

    private static float Sum(UniqueEffect effect, SkillModifier modifier)
    {
        return effect.Modifiers.Where(candidate => candidate.Modifier == modifier).Sum(candidate => candidate.Value);
    }
}
