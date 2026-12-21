using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class PlagueCloudAction(int cloudCount) : IBossAction
{
    private const float CloudRadius = 95f;
    private const float CloudSpeed = 120f;
    private const float CloudSeconds = 12f;
    private const float SpawnDistance = 140f;
    private const float ActionSeconds = 0.8f;

    private float _elapsedSeconds;
    private bool _hasReleased;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasReleased)
        {
            Release(boss);
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= ActionSeconds;
    }

    private void Release(Boss boss)
    {
        _hasReleased = true;
        for (var cloudIndex = 0; cloudIndex < cloudCount; cloudIndex++)
        {
            var offset = Vector2.FromAngle(Mathf.Tau * cloudIndex / cloudCount + boss.Random.NextSingle()) * SpawnDistance;
            boss.Hazards.Add(new PlagueCloudHazard(boss.GlobalPosition + offset, CloudRadius, CloudSpeed, CloudSeconds, boss.Traits.CloudDamage));
        }
    }
}
