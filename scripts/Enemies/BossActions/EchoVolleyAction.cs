using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class EchoVolleyAction : HazardSequenceAction
{
    private const int EchoCount = 3;
    private const int VolleyCount = 2;
    private const float EchoDistance = 380f;
    private const float BeamLength = 1500f;
    private const float StrikeDelay = 1.4f;
    private const float SecondsBetweenVolleys = 1.5f;

    protected override IEnumerable<HazardStep> PlanSteps(Boss boss, IEnemyTarget target)
    {
        var traits = boss.Traits;
        var firstAngle = boss.Random.NextSingle() * Mathf.Tau;
        for (var volleyIndex = 0; volleyIndex < VolleyCount; volleyIndex++)
        {
            var aimPoint = target.GlobalPosition;
            for (var echoIndex = 0; echoIndex < EchoCount; echoIndex++)
            {
                var angle = firstAngle + Mathf.Tau * echoIndex / EchoCount + volleyIndex * Mathf.Pi / EchoCount;
                var origin = aimPoint + Vector2.FromAngle(angle) * EchoDistance;
                var destination = origin + origin.DirectionTo(aimPoint) * BeamLength;
                yield return new HazardStep(
                    volleyIndex * SecondsBetweenVolleys,
                    new LineBlastHazard(
                        origin, destination, traits.TormentRadius * 2f, StrikeDelay, traits.TormentDamage, VoidPoolHazard.VoidColor));
            }
        }
    }
}
