using ArpgBase.Interface;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Mobile;

public partial class TouchControls : Control
{
    private const float AttackRadius = 62f;
    private const float SkillRadius = 38f;
    private const float PotionRadius = 30f;
    private const float SmallRadius = 34f;
    private const float SkillOrbit = 158f;
    private const float FirstSkillAngle = 184f;
    private const float SkillAngleStep = 29f;
    private const float PotionSpacing = 68f;

    private static readonly Vector2 BottomRight = Vector2.One;
    private static readonly Vector2 TopRight = new(1f, 0f);
    private static readonly Vector2 AttackCenter = new(-128f, -118f);
    private static readonly Vector2 DashCenter = new(-372f, -58f);
    private static readonly Vector2 InteractCenter = new(-372f, -140f);
    private static readonly Vector2 FirstPotionCenter = new(-458f, -46f);
    private static readonly Vector2 MenuCenter = new(-240f, 50f);
    private static readonly Vector2 BagCenter = new(-318f, 50f);

    private readonly MoveStick _moveStick = new();
    private readonly List<TouchButton> _buttons = [];
    private readonly TouchShortcutMenu _shortcutMenu = new();

    private TouchIntent _intent = null!;
    private Func<bool> _isCovered = null!;

    public void Initialize(TouchIntent intent, ActionBar actionBar, Theme theme, StyleBox panelStyle, Func<bool> isCovered)
    {
        _intent = intent;
        _isCovered = isCovered;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        _moveStick.Moved += direction => _intent.MoveDirection = direction;
        AddChild(_moveStick);
        AddAttackButton(actionBar);
        AddSkillButtons(actionBar);
        AddPotionButtons(actionBar);
        AddDashButton(actionBar);
        AddTap(SmallRadius, Localize("Usar"), BottomRight, InteractCenter, () => MobilePlatform.Press("interact"));
        AddTap(SmallRadius, Localize("Menu"), TopRight, MenuCenter, () => _shortcutMenu.Visible = true);
        AddTap(SmallRadius, Localize("Bolsa"), TopRight, BagCenter, () => MobilePlatform.Press("toggle_inventory"));
        _shortcutMenu.Initialize(theme, panelStyle);
        AddShortcuts();
        AddSibling(_shortcutMenu);
    }

    public override void _Process(double delta)
    {
        var isUsable = !_shortcutMenu.Visible && !_isCovered() && GetViewport().GuiGetFocusOwner() is not LineEdit;
        if (isUsable == Visible)
        {
            return;
        }

        Visible = isUsable;
        ReleaseEverything();
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible || !TryHandle(inputEvent))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    private bool TryHandle(InputEvent inputEvent)
    {
        return inputEvent switch
        {
            InputEventScreenTouch { Pressed: true } touch => TryPress(touch.Index, touch.Position),
            InputEventScreenTouch touch => TryRelease(touch.Index),
            InputEventScreenDrag drag => TryDrag(drag.Index, drag.Position),
            _ => false
        };
    }

    private bool TryPress(int touchIndex, Vector2 position)
    {
        return _buttons.Any(button => button.TryPress(touchIndex, position)) || _moveStick.TryPress(touchIndex, position);
    }

    private bool TryDrag(int touchIndex, Vector2 position)
    {
        return _buttons.Any(button => button.TryDrag(touchIndex, position)) || _moveStick.TryDrag(touchIndex, position);
    }

    private bool TryRelease(int touchIndex)
    {
        return _buttons.Any(button => button.TryRelease(touchIndex)) || _moveStick.TryRelease(touchIndex);
    }

    private void ReleaseEverything()
    {
        _buttons.ForEach(button => button.Release());
        _moveStick.Release();
        _intent.Release();
    }

    private void AddAttackButton(ActionBar actionBar)
    {
        var button = AddButton(AttackRadius, string.Empty, BottomRight, AttackCenter, () => actionBar.AttackSlot.State);
        AimWith(button, _intent.HoldAttack);
    }

    private void AddSkillButtons(ActionBar actionBar)
    {
        for (var slotIndex = 0; slotIndex < SkillLoadout.SlotCount; slotIndex++)
        {
            var skillSlot = slotIndex;
            var angle = Mathf.DegToRad(FirstSkillAngle + SkillAngleStep * slotIndex);
            var button = AddButton(
                SkillRadius,
                SkillInput.KeyNames[skillSlot],
                BottomRight,
                AttackCenter + Vector2.FromAngle(angle) * SkillOrbit,
                () => actionBar.SkillSlots[skillSlot].State);
            AimWith(button, isHeld => _intent.HoldSkill(skillSlot, isHeld));
        }
    }

    private void AddPotionButtons(ActionBar actionBar)
    {
        for (var slotIndex = 0; slotIndex < PotionBelt.SlotCount; slotIndex++)
        {
            var potionSlot = slotIndex;
            var button = AddButton(
                PotionRadius,
                string.Empty,
                BottomRight,
                FirstPotionCenter + Vector2.Left * PotionSpacing * (PotionBelt.SlotCount - 1 - slotIndex),
                () => actionBar.PotionSlots[potionSlot].State);
            button.TouchStarted += () => _intent.TapPotion(potionSlot);
        }
    }

    private void AddDashButton(ActionBar actionBar)
    {
        var button = AddButton(SmallRadius, string.Empty, BottomRight, DashCenter, () => actionBar.DashSlot.State);
        button.TouchStarted += _intent.TapDash;
    }

    private void AimWith(TouchButton button, Action<bool> hold)
    {
        button.TouchStarted += () =>
        {
            _intent.AimDirection = Vector2.Zero;
            hold(true);
        };
        button.Dragged += direction => _intent.AimDirection = direction;
        button.TouchEnded += () =>
        {
            _intent.AimDirection = Vector2.Zero;
            hold(false);
        };
    }

    private void AddTap(float radius, string text, Vector2 corner, Vector2 center, Action tap)
    {
        AddButton(radius, text, corner, center, null).TouchStarted += tap;
    }

    private TouchButton AddButton(
        float radius, string text, Vector2 corner, Vector2 center, Func<ActionSlotState>? readState)
    {
        var button = new TouchButton();
        button.Initialize(radius, text, readState);
        AddChild(button);
        button.PlaceFromCorner(corner, center);
        _buttons.Add(button);
        return button;
    }

    private void AddShortcuts()
    {
        AddShortcut(Localize("Personagem"), "toggle_character");
        AddShortcut(Localize("Inventário"), "toggle_inventory");
        AddShortcut(Localize("Diário"), "toggle_journal");
        AddShortcut(Localize("Mapa do mundo"), "toggle_map");
        AddShortcut(Localize("Mapa da área"), "toggle_area_map");
        AddShortcut(Localize("Bestiário"), "toggle_bestiary");
        AddShortcut(Localize("Sala"), "toggle_room");
        AddShortcut(Localize("Chat"), "open_chat");
        _shortcutMenu.Add(Localize("Portal"), _intent.TapPortal);
        AddShortcut(Localize("Trocar armas"), "swap_weapons");
        AddShortcut(Localize("Opções e sair"), "close_windows");
    }

    private void AddShortcut(string title, string action)
    {
        _shortcutMenu.Add(title, () => MobilePlatform.Press(action));
    }
}
