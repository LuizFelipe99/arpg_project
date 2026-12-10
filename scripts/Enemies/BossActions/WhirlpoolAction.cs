using ArpgBase.Combat.Hazards;
using ArpgBase.Players;

namespace ArpgBase.Enemies.BossActions;

public sealed class WhirlpoolAction : IBossAction
{
    private const float DurationSeconds = 3.4f;
    private const float PullSpeed = 125f;
    private const float BlastRadius = 235f;

    private float _elapsedSeconds;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        if (_elapsedSeconds == 0f)
        {
            boss.Announce("Redemoinho! Fuja do centro!");
            boss.Hazards.Add(new BlastHazard(
                boss.GlobalPosition, BlastRadius, DurationSeconds, boss.Traits.BlastDamage * 1.4f));
        }

        _elapsedSeconds += elapsedSeconds;
        target.Pull(target.GlobalPosition.DirectionTo(boss.GlobalPosition) * PullSpeed);
        return _elapsedSeconds >= DurationSeconds;
    }
}
