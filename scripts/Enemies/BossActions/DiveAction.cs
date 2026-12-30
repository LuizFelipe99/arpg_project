using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class DiveAction(int surfacingCount) : IBossAction
{
    private const float SinkSeconds = 0.5f;
    private const float MaximumSwimSeconds = 2.4f;
    private const float MinimumSwimSeconds = 0.9f;
    private const float SwimSpeed = 300f;
    private const float StrikeDistance = 26f;
    private const float SurfaceSeconds = 0.8f;
    private const float SurfaceRadius = 125f;
    private const float StrandedSeconds = 3.2f;

    private int _remainingSurfacings = surfacingCount;
    private float _stageSeconds;
    private DiveStage _stage = DiveStage.Sinking;

    private enum DiveStage
    {
        Sinking,
        Swimming,
        Surfacing
    }

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (_stage == DiveStage.Sinking && _stageSeconds == 0f)
        {
            boss.Announce(Localize("Ela mergulhou! Siga a mancha na água e saia de cima!"));
            boss.IsSubmerged = true;
        }

        _stageSeconds += elapsedSeconds;
        return _stage switch
        {
            DiveStage.Sinking => Sink(),
            DiveStage.Swimming => Swim(boss, target, elapsedSeconds),
            _ => Surface(boss)
        };
    }

    private bool Sink()
    {
        if (_stageSeconds >= SinkSeconds)
        {
            EnterStage(DiveStage.Swimming);
        }

        return false;
    }

    private bool Swim(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        boss.GlobalPosition = boss.GlobalPosition.MoveToward(target.GlobalPosition, SwimSpeed * elapsedSeconds);
        var hasArrived = boss.GlobalPosition.DistanceTo(target.GlobalPosition) <= StrikeDistance;
        var canStrike = hasArrived && _stageSeconds >= MinimumSwimSeconds;
        if (!canStrike && _stageSeconds < MaximumSwimSeconds)
        {
            return false;
        }

        if (!boss.Layout.IsWalkable(ZoneLayout.ToCell(boss.GlobalPosition)))
        {
            boss.GlobalPosition = target.GlobalPosition;
        }

        boss.Unleash(new BlastHazard(boss.GlobalPosition, SurfaceRadius, SurfaceSeconds, boss.Traits.BlastDamage));
        EnterStage(DiveStage.Surfacing);
        return false;
    }

    private bool Surface(Boss boss)
    {
        if (_stageSeconds < SurfaceSeconds)
        {
            return false;
        }

        _remainingSurfacings--;
        if (_remainingSurfacings > 0)
        {
            EnterStage(DiveStage.Swimming);
            return false;
        }

        boss.IsSubmerged = false;
        boss.Announce(Localize("Ela encalhou! Ataque agora!"));
        boss.PlanAction(new StunnedAction(StrandedSeconds, true));
        return true;
    }

    private void EnterStage(DiveStage stage)
    {
        _stage = stage;
        _stageSeconds = 0f;
    }
}
