using ArpgBase.Skills;

namespace ArpgBase.Items;

public sealed record UniqueModifier(SkillModifier Modifier, float Value);

public sealed record UniqueEffect(
    string SkillId,
    SkillTransformation? Transformation,
    IReadOnlyList<UniqueModifier> Modifiers,
    string Description = "");

public sealed record UniqueDefinition(
    string Id,
    string Name,
    string BossEnemyId,
    string ClassId,
    string BaseItemId,
    string Lore,
    UniqueEffect Effect,
    UniqueEffect? SecondEffect = null,
    IReadOnlyList<UniquePower>? Powers = null,
    bool IsHeroic = false)
{
    public IReadOnlyList<UniqueEffect> Effects => SecondEffect is null ? [Effect] : [Effect, SecondEffect];

    public IReadOnlyList<UniquePower> GrantedPowers => Powers ?? [];
}

public sealed record UniqueRules(
    float DropChance,
    IReadOnlyList<float> HeroicDropChances,
    float HeroicBonusRatio,
    IReadOnlyList<int> FragmentsPerKill,
    int FragmentsPerExchange,
    IReadOnlyList<UniqueDefinition> Items)
{
    public int CountFragments(int difficultyIndex)
    {
        return FragmentsPerKill[Math.Clamp(difficultyIndex, 0, FragmentsPerKill.Count - 1)];
    }

    public float FindHeroicDropChance(int difficultyIndex, float uniqueChanceBonus)
    {
        var baseChance = HeroicDropChances[Math.Clamp(difficultyIndex, 0, HeroicDropChances.Count - 1)];
        return baseChance <= 0f ? 0f : baseChance + uniqueChanceBonus * HeroicBonusRatio;
    }

    public static string CreateFragmentId(string bossEnemyId) => $"fragment_{bossEnemyId}";
}
