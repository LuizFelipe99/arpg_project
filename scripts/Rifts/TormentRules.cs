namespace ArpgBase.Rifts;

public sealed record TormentRules(
    int MinimumRiftLevel,
    float KeyDropChance,
    int FightRiftLevel,
    int FinalFightRiftLevel,
    float ProfaneDropChance,
    float UniqueChanceBonus,
    int AscensionEssenceCount,
    int FinalAscensionEssenceCount,
    RiftReward Reward,
    RiftBossDefinition FinalBoss)
{
    public const string KeyPrefix = "torment_key_";

    public static string FindKeyId(string bossId) => KeyPrefix + bossId;
}
