using Godot;

namespace ArpgBase.Players;

public sealed class WalkOrder
{
    private Node2D? _target;
    private float _reachDistance;
    private Action? _reached;

    public void Start(Node2D target, float reachDistance, Action reached)
    {
        _target = target;
        _reachDistance = reachDistance;
        _reached = reached;
    }

    public void Cancel()
    {
        _target = null;
        _reached = null;
    }

    public PlayerCommand Steer(PlayerCommand command, Vector2 position)
    {
        if (_target is null || _reached is null)
        {
            return command;
        }

        if (IsInterrupted(command) || !GodotObject.IsInstanceValid(_target) || _target.IsQueuedForDeletion())
        {
            Cancel();
            return command;
        }

        var targetPosition = _target.GlobalPosition;
        if (position.DistanceTo(targetPosition) > _reachDistance)
        {
            return command with { MoveDirection = position.DirectionTo(targetPosition) };
        }

        var reached = _reached;
        Cancel();
        reached();
        return command;
    }

    private static bool IsInterrupted(PlayerCommand command)
    {
        return command.MoveDirection != Vector2.Zero
            || command.IsAttacking
            || command.IsDashRequested
            || command.RequestedSkillSlots.Count > 0;
    }
}
