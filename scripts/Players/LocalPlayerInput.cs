using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Players;

public sealed class LocalPlayerInput : IPlayerCommandSource
{
    public PlayerCommand ReadCommand(Player player)
    {
        if (player.GetViewport().GuiGetFocusOwner() is LineEdit)
        {
            return new PlayerCommand(Vector2.Zero, player.GetGlobalMousePosition(), false, false, false, [], []);
        }

        var isPointerOverInterface = player.GetViewport().GuiGetHoveredControl() is not null;
        return new PlayerCommand(
            Input.GetVector("move_left", "move_right", "move_up", "move_down"),
            player.GetGlobalMousePosition(),
            !isPointerOverInterface && Input.IsActionPressed("attack"),
            Input.IsActionJustPressed("dash"),
            Input.IsActionJustPressed("open_portal"),
            isPointerOverInterface ? [] : ReadRequestedSkillSlots(),
            ReadRequestedPotionSlots());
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
