namespace ArpgBase.Players.Powers;

public readonly record struct PowerMoment(
    float TargetLifeRatio,
    bool IsTargetAfflicted,
    float OwnLifeRatio,
    float OwnManaRatio);
