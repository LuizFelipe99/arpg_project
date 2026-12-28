using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Mobile;

public partial class SkillShortcutRow : HBoxContainer
{
    private const int FontSize = 16;

    private static readonly Vector2 ButtonSize = new(64f, 44f);

    public void Initialize(Action<int> assign)
    {
        Alignment = AlignmentMode.Center;
        AddThemeConstantOverride("separation", 10);
        AddChild(new Label { Text = Localize("Toque na magia e escolha o botão:") });
        for (var slotIndex = 0; slotIndex < SkillLoadout.SlotCount; slotIndex++)
        {
            var chosenSlot = slotIndex;
            var button = new Button
            {
                Text = SkillInput.KeyNames[slotIndex],
                CustomMinimumSize = ButtonSize,
                FocusMode = FocusModeEnum.None
            };
            button.AddThemeFontSizeOverride("font_size", FontSize);
            button.Pressed += () => assign(chosenSlot);
            AddChild(button);
        }
    }
}
