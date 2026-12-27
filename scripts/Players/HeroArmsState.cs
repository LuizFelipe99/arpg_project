namespace ArpgBase.Players;

public readonly record struct HeroArmsState(
    bool IsWalking,
    int FrameIndex,
    float AimAngle,
    float Reach,
    float Swing,
    float Engagement,
    float ShieldPush);
