namespace ArpgBase.Skills;

public sealed record FlickerTuning(
    float JumpInterval,
    float JumpSeconds,
    float RecoverySeconds,
    float CameraSlack,
    float CameraGlideSeconds,
    float CameraMaximumSpeed,
    float TrailSeconds,
    float TrailOpacity);
