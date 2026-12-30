using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class TentacleGrabAction(int grabCount) : IBossAction
{
    private const float GrabRadius = 64f;
    private const float GrabDelay = 0.95f;
    private const float SecondsBetweenGrabs = 0.55f;
    private const float RecoverySeconds = 1.2f;
    private const float HoldSeconds = 1.1f;

    private int _launchedGrabs;
    private float _waitSeconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            return false;
        }

        if (_launchedGrabs == grabCount)
        {
            return true;
        }

        if (_launchedGrabs == 0)
        {
            boss.Announce(Localize("Tentáculos! Não fique parado!"));
        }

        foreach (var prey in boss.FindTargetsNear(float.MaxValue))
        {
            boss.Unleash(new TentacleGrabHazard(
                prey.GlobalPosition, GrabRadius, GrabDelay, boss.Traits.LineDamage, HoldSeconds));
        }

        _launchedGrabs++;
        _waitSeconds = _launchedGrabs == grabCount ? RecoverySeconds : SecondsBetweenGrabs;
        return false;
    }
}
