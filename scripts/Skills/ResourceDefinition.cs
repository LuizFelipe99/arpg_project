namespace ArpgBase.Skills;

public sealed record ResourceDefinition(
    string Id,
    string Name,
    string ColorHex,
    float Maximum,
    float GainPerAttackHit,
    float GainPerLifeLostPercent,
    float DecayPerSecond,
    float DecayDelaySeconds);
