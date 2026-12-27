namespace ArpgBase.Players;

public readonly record struct HeroArmsState(
    bool IsWalking,
    int FrameIndex,
    float AimAngle,
    float WeaponAngle,
    float Reach,
    float Rise,
    float Swing,
    float Engagement,
    float ShieldPush,
    float Draw,
    float Hold);
