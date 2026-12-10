using ArpgBase.Combat.Hazards;
using ArpgBase.Players;

namespace ArpgBase.Enemies.BossActions;

public sealed class GlacialGazeAction : IBossAction
{
    private const float WarningSeconds = 3.1f;
    private const float RecoverySeconds = 1.4f;

    private float _elapsedSeconds;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        if (_elapsedSeconds == 0f)
        {
            boss.Announce("Olhar Glacial! Esconda-se atrás de um pilar!");
            boss.Hazards.Add(new GlacialGazeHazard(
                boss.Layout, boss.GlobalPosition, WarningSeconds, boss.Traits.SweepDamage));
        }

        _elapsedSeconds += elapsedSeconds;
        boss.IsVulnerable = _elapsedSeconds is > WarningSeconds and < WarningSeconds + RecoverySeconds;
        return !boss.IsVulnerable && _elapsedSeconds > WarningSeconds;
    }
}
