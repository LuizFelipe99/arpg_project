using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Players;

public sealed class LocalPlayerInput : IPlayerCommandSource
{
    public PlayerCommand ReadCommand(Player player)
    {
        if (player.GetViewport().GuiGetFocusOwner() is LineEdit)
        {
            return new PlayerCommand(
                Vector2.Zero, player.GetGlobalMousePosition(), false, false, false, false, false, []);
        }

        var isPointerOverInterface = player.GetViewport().GuiGetHoveredControl() is not null;
        return new PlayerCommand(
            Input.GetVector("move_left", "move_right", "move_up", "move_down"),
            player.GetGlobalMousePosition(),
            !isPointerOverInterface && Input.IsActionPressed("attack"),
            Input.IsActionJustPressed("dash"),
            Input.IsActionJustPressed("use_health_potion"),
            Input.IsActionJustPressed("use_mana_potion"),
            Input.IsActionJustPressed("open_portal"),
            isPointerOverInterface ? [] : ReadRequestedSkillSlots(),
            ReadRequestedEffectPotionSlots());
    }

    private static List<int> ReadRequestedEffectPotionSlots()
    {
        return Enumerable.Range(0, EffectPotionBelt.SlotCount)
            .Where(slotIndex => Input.IsActionJustPressed(EffectPotionInput.Actions[slotIndex]))
            .ToList();
    }

    private static List<int> ReadRequestedSkillSlots()
    {
        return Enumerable.Range(0, SkillLoadout.SlotCount)
            .Where(slotIndex => Input.IsActionPressed(SkillInput.Actions[slotIndex]))
            .ToList();
    }
}
