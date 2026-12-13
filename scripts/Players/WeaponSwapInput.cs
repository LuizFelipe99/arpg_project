using ArpgBase.Core;
using Godot;

namespace ArpgBase.Players;

public partial class WeaponSwapInput : Node
{
    private const float SwapCooldownSeconds = 0.5f;

    private readonly Cooldown _cooldown = new();

    private Character _character = null!;
    private Func<bool> _isBlocked = () => false;

    public void Initialize(Character character, Func<bool> isBlocked)
    {
        _character = character;
        _isBlocked = isBlocked;
    }

    public override void _Process(double delta)
    {
        _cooldown.Advance((float)delta);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("swap_weapons") || _isBlocked() || !_cooldown.IsReady)
        {
            return;
        }

        _cooldown.Start(SwapCooldownSeconds);
        _character.SwapWeaponSets();
        GetViewport().SetInputAsHandled();
    }
}
