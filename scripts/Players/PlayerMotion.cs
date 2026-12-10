using Godot;

namespace ArpgBase.Players;

public readonly record struct PlayerMotion(
    Vector2 Position,
    float AimAngle,
    float LiftRatio,
    bool IsDashing,
    int AttackCount);
