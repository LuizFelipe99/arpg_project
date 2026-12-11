using Godot;

namespace ArpgBase.Players;

public sealed class IdleCommandSource : IPlayerCommandSource
{
    public PlayerCommand ReadCommand(Player player)
    {
        return new PlayerCommand(Vector2.Zero, player.GlobalPosition, false, false, false, false, false, []);
    }
}
