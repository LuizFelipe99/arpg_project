using ArpgBase.Combat;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies;

public sealed record EnemyDefinition(
    string Id,
    string Name,
    string TexturePath,
    string BloodColor,
    float Health,
    float Damage,
    float Speed,
    float AttackRange,
    float AttackInterval,
    float Experience,
    float DropChance,
    float KnockbackFactor,
    float Scale,
    float ProjectileSpeed = 0f,
    string ProjectileColor = "ffffff",
    float SlowOnHit = 0f,
    float DeathBlastRadius = 0f,
    EnemyAnimation? Animation = null,
    string? TintHex = null,
    IReadOnlyDictionary<Element, float>? Resistances = null,
    float ChaseSpeed = 0f,
    float ChaseDistance = 230f,
    Element AttackElement = Element.Physical)
{
    public bool IsRanged => ProjectileSpeed > 0f;

    public Color BodyTint => TintHex is null ? Colors.White : Color.FromHtml(TintHex);
}

public readonly record struct EnemySteering(
    Vector2 TargetPosition,
    Vector2 PursuitDirection,
    Vector2 Separation,
    bool HasClearPath,
    bool IsAwayFromWalls = false);

public readonly record struct EnemySpawn(
    EnemyDefinition Definition,
    int Level,
    bool IsElite,
    Vector2 Position,
    DifficultyDefinition Difficulty);
