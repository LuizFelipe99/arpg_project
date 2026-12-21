using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class SeismicLeapAction(int leapCount) : IBossAction
{
    private const float CrouchSeconds = 0.4f;
    private const float FlightSeconds = 1.25f;
    private const float RecoverySeconds = 0.55f;
    private const float FinalRecoverySeconds = 1.1f;
    private const float LeapHeight = 150f;

    private int _remainingLeaps = leapCount;
    private float _stageSeconds;
    private Vector2 _start;
    private Vector2 _landing;
    private LeapStage _stage = LeapStage.Crouching;

    private enum LeapStage
    {
        Crouching,
        Flying,
        Recovering
    }

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _stageSeconds += elapsedSeconds;
        return _stage switch
        {
            LeapStage.Crouching => Crouch(boss, target),
            LeapStage.Flying => Fly(boss),
            _ => Recover()
        };
    }

    private bool Crouch(Boss boss, IEnemyTarget target)
    {
        if (_stageSeconds < CrouchSeconds)
        {
            return false;
        }

        _start = boss.GlobalPosition;
        _landing = FindLanding(boss, target.GlobalPosition);
        var traits = boss.Traits;
        boss.Hazards.Add(new SeismicLeapHazard(
            _landing, traits.LeapRadius, traits.QuakeRadius, FlightSeconds, traits.LeapDamage, traits.ParalysisSeconds));
        EnterStage(LeapStage.Flying);
        return false;
    }

    private bool Fly(Boss boss)
    {
        var progress = Mathf.Clamp(_stageSeconds / FlightSeconds, 0f, 1f);
        boss.GlobalPosition = _start.Lerp(_landing, progress);
        boss.Lift(Mathf.Sin(progress * Mathf.Pi) * LeapHeight);
        if (progress < 1f)
        {
            return false;
        }

        boss.Lift(0f);
        _remainingLeaps--;
        EnterStage(LeapStage.Recovering);
        return false;
    }

    private bool Recover()
    {
        var recoverySeconds = _remainingLeaps > 0 ? RecoverySeconds : FinalRecoverySeconds;
        if (_stageSeconds < recoverySeconds)
        {
            return false;
        }

        if (_remainingLeaps == 0)
        {
            return true;
        }

        EnterStage(LeapStage.Crouching);
        return false;
    }

    private void EnterStage(LeapStage stage)
    {
        _stage = stage;
        _stageSeconds = 0f;
    }

    private static Vector2 FindLanding(Boss boss, Vector2 targetPosition)
    {
        return boss.Layout.IsWalkable(ZoneLayout.ToCell(targetPosition)) ? targetPosition : boss.GlobalPosition;
    }
}
