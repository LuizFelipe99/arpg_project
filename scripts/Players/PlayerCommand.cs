using Godot;

namespace ArpgBase.Players;

public readonly record struct PlayerCommand(
    Vector2 MoveDirection,
    Vector2 AimPosition,
    bool IsAttacking,
    bool IsDashRequested,
    bool IsHealthPotionRequested,
    bool IsManaPotionRequested,
    bool IsPortalRequested,
    IReadOnlyList<int> RequestedSkillSlots,
    IReadOnlyList<int>? RequestedEffectPotionSlots = null);

public interface IPlayerCommandSource
{
    PlayerCommand ReadCommand(Player player);
}
