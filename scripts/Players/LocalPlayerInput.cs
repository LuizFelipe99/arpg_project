using ArpgBase.Core;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Players;

public sealed class LocalPlayerInput : IPlayerCommandSource
{
    private const float MouseWalkDeadZone = 14f;

    public PlayerCommand ReadCommand(Player player)
    {
        if (player.GetViewport().GuiGetFocusOwner() is LineEdit)
        {
            return new PlayerCommand(Vector2.Zero, player.GetGlobalMousePosition(), false, false, false, [], []);
        }

        var isPointerOverInterface = player.GetViewport().GuiGetHoveredControl() is not null;
        var isLeftHeld = !isPointerOverInterface && Input.IsActionPressed("attack");
        var isWalkingByMouse = GameSettings.LeftClickAction == LeftClickAction.Move && !Input.IsKeyPressed(Key.Shift);
        var keyboardDirection = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        return new PlayerCommand(
            isLeftHeld && isWalkingByMouse && keyboardDirection == Vector2.Zero
                ? ReadMouseWalkDirection(player)
                : keyboardDirection,
            player.GetGlobalMousePosition(),
            isLeftHeld && !isWalkingByMouse,
            Input.IsActionJustPressed("dash"),
            Input.IsActionJustPressed("open_portal"),
            isPointerOverInterface ? [] : ReadRequestedSkillSlots(),
            ReadRequestedPotionSlots());
    }

    private static Vector2 ReadMouseWalkDirection(Player player)
    {
        var offset = player.GetGlobalMousePosition() - player.GlobalPosition;
        return offset.Length() < MouseWalkDeadZone ? Vector2.Zero : offset.Normalized();
    }

    private static List<int> ReadRequestedPotionSlots()
    {
        return Enumerable.Range(0, PotionBelt.SlotCount)
            .Where(slotIndex => Input.IsActionJustPressed(PotionInput.Actions[slotIndex]))
            .ToList();
    }

    private static List<int> ReadRequestedSkillSlots()
    {
        return Enumerable.Range(0, SkillLoadout.SlotCount)
            .Where(slotIndex => Input.IsActionPressed(SkillInput.Actions[slotIndex]))
            .ToList();
    }
}
