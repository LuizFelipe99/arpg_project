using Godot;

namespace ArpgBase.Mobile;

public sealed class TouchIntent
{
    private readonly HashSet<int> _heldSkillSlots = [];
    private readonly HashSet<int> _tappedSkillSlots = [];
    private readonly HashSet<int> _tappedPotionSlots = [];

    private bool _isAttackTapped;
    private bool _isAttackHeld;
    private bool _isDashTapped;
    private bool _isPortalTapped;

    public Vector2 MoveDirection { get; set; }
    public Vector2 AimDirection { get; set; }

    public void HoldAttack(bool isHeld)
    {
        _isAttackHeld = isHeld;
        _isAttackTapped |= isHeld;
    }

    public void HoldSkill(int slotIndex, bool isHeld)
    {
        if (!isHeld)
        {
            _heldSkillSlots.Remove(slotIndex);
            return;
        }

        _heldSkillSlots.Add(slotIndex);
        _tappedSkillSlots.Add(slotIndex);
    }

    public void TapPotion(int slotIndex) => _tappedPotionSlots.Add(slotIndex);

    public void TapDash() => _isDashTapped = true;

    public void TapPortal() => _isPortalTapped = true;

    public bool TakeAttack() => Take(ref _isAttackTapped) || _isAttackHeld;

    public bool TakeDash() => Take(ref _isDashTapped);

    public bool TakePortal() => Take(ref _isPortalTapped);

    public List<int> TakeSkillSlots()
    {
        var requestedSlots = _heldSkillSlots.Union(_tappedSkillSlots).Order().ToList();
        _tappedSkillSlots.Clear();
        return requestedSlots;
    }

    public List<int> TakePotionSlots()
    {
        var requestedSlots = _tappedPotionSlots.Order().ToList();
        _tappedPotionSlots.Clear();
        return requestedSlots;
    }

    public void Release()
    {
        MoveDirection = Vector2.Zero;
        AimDirection = Vector2.Zero;
        _isAttackHeld = false;
        _isAttackTapped = false;
        _heldSkillSlots.Clear();
        _tappedSkillSlots.Clear();
    }

    private static bool Take(ref bool isTapped)
    {
        var wasTapped = isTapped;
        isTapped = false;
        return wasTapped;
    }
}
