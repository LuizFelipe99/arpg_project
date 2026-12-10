using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class OrbAction(int phase) : IBossAction
{
    private const float RingInterval = 0.6f;
    private const float OrbSpeed = 235f;

    private readonly int _ringCount = 2 + phase;
    private int _launchedRings;
    private float _timeUntilRing = 0.5f;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        _timeUntilRing -= elapsedSeconds;
        if (_timeUntilRing > 0f)
        {
            return false;
        }

        if (_launchedRings == _ringCount)
        {
            return true;
        }

        LaunchRing(boss, boss.Traits.OrbCount, _launchedRings * 0.5f);
        _launchedRings++;
        _timeUntilRing = RingInterval;
        return false;
    }

    public static void LaunchRing(Boss boss, int orbCount, float offsetInOrbs)
    {
        for (var orbIndex = 0; orbIndex < orbCount; orbIndex++)
        {
            var direction = Vector2.FromAngle(Mathf.Tau * (orbIndex + offsetInOrbs) / orbCount);
            boss.Hazards.Add(new OrbHazard(
                boss.GlobalPosition, direction * OrbSpeed, boss.Traits.OrbDamage, 0f, boss.SignatureColor));
        }
    }
}
