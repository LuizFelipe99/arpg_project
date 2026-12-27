using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class WhirlpoolAction : IBossAction
{
    private const float DurationSeconds = 3.4f;
    private const float PullSpeed = 125f;
    private const float BlastRadius = 235f;

    private float _elapsedSeconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (_elapsedSeconds == 0f)
        {
            boss.Announce(Localize("Redemoinho! Fuja do centro!"));
            boss.Hazards.Add(new BlastHazard(
                boss.GlobalPosition, BlastRadius, DurationSeconds, boss.Traits.BlastDamage * 1.4f));
            boss.Hazards.Add(new WhirlpoolHazard(boss.GlobalPosition, DurationSeconds, PullSpeed));
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= DurationSeconds;
    }
}
