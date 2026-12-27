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
    UniqueEffect Effect);

public sealed record UniqueRules(
    float DropChance,
    IReadOnlyList<int> FragmentsPerKill,
    int FragmentsPerExchange,
    IReadOnlyList<UniqueDefinition> Items)
{
    public int CountFragments(int difficultyIndex)
    {
        return FragmentsPerKill[Math.Clamp(difficultyIndex, 0, FragmentsPerKill.Count - 1)];
    }

    public static string CreateFragmentId(string bossEnemyId) => $"fragment_{bossEnemyId}";
}
