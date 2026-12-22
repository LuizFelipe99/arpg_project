using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public readonly record struct HazardStep(float Seconds, IHazard Hazard);

public abstract class HazardSequenceAction : IBossAction
{
    private const float RecoverySeconds = 0.8f;

    private List<HazardStep>? _steps;
    private float _elapsedSeconds;
    private int _nextStepIndex;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _steps ??= [.. PlanSteps(boss, target).OrderBy(step => step.Seconds)];
        _elapsedSeconds += elapsedSeconds;
        while (_nextStepIndex < _steps.Count && _steps[_nextStepIndex].Seconds <= _elapsedSeconds)
        {
            boss.Hazards.Add(_steps[_nextStepIndex].Hazard);
            _nextStepIndex++;
        }

        var lastStepSeconds = _steps.Count > 0 ? _steps[^1].Seconds : 0f;
        return _nextStepIndex >= _steps.Count && _elapsedSeconds >= lastStepSeconds + RecoverySeconds;
    }

    protected abstract IEnumerable<HazardStep> PlanSteps(Boss boss, IEnemyTarget target);

    protected static bool IsWalkable(Boss boss, Vector2 position)
    {
        return boss.Layout.IsWalkable(ZoneLayout.ToCell(position));
    }
}
