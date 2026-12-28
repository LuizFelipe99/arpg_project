using ArpgBase.Enemies;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Mobile;

public sealed class TouchCommandSource(TouchIntent intent, EnemyHorde horde) : IPlayerCommandSource
{
    private const float AutomaticAimRange = 620f;
    private const float ShortestAim = 90f;
    private const float FarthestAim = 460f;

    private Vector2 _facing = Vector2.Down;

    public PlayerCommand ReadCommand(Player player)
    {
        if (intent.MoveDirection != Vector2.Zero)
        {
            _facing = intent.MoveDirection.Normalized();
        }

        var isAttacking = intent.TakeAttack();
        var skillSlots = intent.TakeSkillSlots();
        return new PlayerCommand(
            intent.MoveDirection,
            FindAimPosition(player, isAttacking || skillSlots.Count > 0),
            isAttacking,
            intent.TakeDash(),
            intent.TakePortal(),
            skillSlots,
            intent.TakePotionSlots());
    }

    private Vector2 FindAimPosition(Player player, bool isActing)
    {
        if (intent.AimDirection != Vector2.Zero)
        {
            _facing = intent.AimDirection.Normalized();
            var distance = Mathf.Lerp(ShortestAim, FarthestAim, Mathf.Min(1f, intent.AimDirection.Length()));
            return player.GlobalPosition + _facing * distance;
        }

        if (!isActing || FindNearestEnemy(player.GlobalPosition) is not { } enemy)
        {
            return player.GlobalPosition + _facing * ShortestAim;
        }

        _facing = player.GlobalPosition.DirectionTo(enemy.GlobalPosition);
        return enemy.GlobalPosition;
    }

    private Enemy? FindNearestEnemy(Vector2 position)
    {
        return horde.FindWithin(position, AutomaticAimRange)
            .Where(enemy => enemy.IsAlive)
            .MinBy(enemy => enemy.GlobalPosition.DistanceSquaredTo(position));
    }
}
