using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat;

public readonly record struct ShotRequest(Player Shooter, Vector2 Origin, Vector2 Direction);

public readonly record struct SkillCast(
    Player Caster,
    SkillProfile Profile,
    Vector2 Origin,
    Vector2 Direction,
    Vector2 AimPosition)
{
    public SkillCast FocusOn(SkillTransformation kind) => this with { Profile = Profile.FocusOn(kind) };
}

public readonly record struct DamageHit(
    float Amount,
    bool IsCritical,
    Vector2 Direction,
    Player Source,
    Element Element,
    bool IsPeriodic = false,
    bool IsDeathEffect = false,
    bool IsFromAlly = false);

public readonly record struct ProjectileSpec(
    Vector2 Origin,
    Vector2 Direction,
    float Speed,
    float LifetimeSeconds,
    float VisualScale,
    ElementPalette Palette,
    bool IsPiercing = false,
    ProjectileLook Look = ProjectileLook.Orb,
    bool IsInfused = false)
{
    public SkillVisual Visual { get; init; } = SkillVisual.Default;

    public Element Element { get; init; } = Element.Arcane;
}
