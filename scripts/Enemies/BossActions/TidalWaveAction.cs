using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class TidalWaveAction(int waveCount) : IBossAction
{
    private const float WaveInterval = 2.1f;
    private const float FinalWaveSeconds = 3.6f;
    private const float GapRange = 250f;

    private readonly bool _startsFromLeft = GD.Randf() < 0.5f;
    private int _launchedWaves;
    private float _timeUntilWave;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        if (_launchedWaves == 0)
        {
            boss.Announce("Maré alta! Passe pela abertura!");
        }

        _timeUntilWave -= elapsedSeconds;
        if (_timeUntilWave > 0f)
        {
            return false;
        }

        if (_launchedWaves == waveCount)
        {
            return true;
        }

        var bounds = boss.Layout.Bounds;
        var gapCenter = bounds.GetCenter().Y + Mathf.Lerp(-GapRange, GapRange, boss.Random.NextSingle());
        var isMovingRight = _launchedWaves % 2 == 0 == _startsFromLeft;
        boss.Hazards.Add(new TidalWaveHazard(bounds, isMovingRight, gapCenter, boss.Traits.SweepDamage));
        _launchedWaves++;
        _timeUntilWave = _launchedWaves == waveCount ? FinalWaveSeconds : WaveInterval;
        return false;
    }
}
