namespace ArpgBase.Players;

public sealed record CompanionDefinition(
    string Name,
    float FetchRadius,
    float FlySpeed,
    float FollowDistance,
    float RestRadius,
    float FollowSharpness,
    float GrabDistance,
    float TeleportDistance,
    float CarrySeconds);
