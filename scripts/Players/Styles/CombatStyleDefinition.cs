namespace ArpgBase.Players.Styles;

public enum CombatStyleKind
{
    Alternation,
    SoulHarvest,
    Command,
    Surrounded,
    Retribution,
    Duel,
    Barrage,
    Momentum,
    Aim
}

public sealed record CombatStyleDefinition(
    string ClassId,
    CombatStyleKind Kind,
    string Name,
    string Description,
    string ColorHex,
    float MaximumCharge,
    float HoldSeconds = 0f,
    float LossPerSecond = 0f,
    float GainPerSecond = 0f,
    float GainPerWoundPercent = 0f,
    float GainPerBlock = 0f,
    float DamagePerCharge = 0f,
    float ReleaseDamagePerCharge = 0f,
    string? ReleaseSkillId = null,
    float DamageReductionPerCharge = 0f,
    float BlockChancePerCharge = 0f,
    float AttackSpeedPerCharge = 0f,
    float MoveSpeedPerCharge = 0f,
    float EffectPowerPerCharge = 0f,
    float Range = 0f,
    float NearDamageBonus = 0f,
    float FarDamagePenalty = 0f,
    float NearHealingFraction = 0f);
