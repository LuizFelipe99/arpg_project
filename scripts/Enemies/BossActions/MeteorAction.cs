using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class MeteorAction(int phase) : IBossAction
{
    private const float VolleyInterval = 0.75f;
    private const float ImpactDelay = 1.15f;
    private const float ScatterDistance = 340f;

    private int _remainingVolleys = 1 + phase;
    private float _timeUntilVolley;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        _timeUntilVolley -= elapsedSeconds;
        if (_timeUntilVolley > 0f)
        {
            return false;
        }

        if (_remainingVolleys == 0)
        {
            return true;
        }

        _remainingVolleys--;
        _timeUntilVolley = VolleyInterval;
        LaunchVolley(boss, target);
        return false;
    }

    private static void LaunchVolley(Boss boss, Player target)
    {
        var traits = boss.Traits;
        boss.Hazards.Add(new BlastHazard(
            target.GlobalPosition, traits.BlastRadius, ImpactDelay, traits.BlastDamage));
        for (var meteorIndex = 1; meteorIndex < traits.BlastCount; meteorIndex++)
        {
            var direction = Vector2.FromAngle(boss.Random.NextSingle() * Mathf.Tau);
            var distance = Mathf.Lerp(traits.BlastRadius, ScatterDistance, boss.Random.NextSingle());
            var position = target.GlobalPosition + direction * distance;
            if (!boss.Layout.IsWalkable(ZoneLayout.ToCell(position)))
            {
                continue;
            }

            boss.Hazards.Add(new BlastHazard(position, traits.BlastRadius, ImpactDelay, traits.BlastDamage));
        }
    }
}
