using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class IceLanceAction(int phase) : IBossAction
{
    private const float LanceInterval = 0.42f;
    private const float WarningSeconds = 0.95f;
    private const float LanceWidth = 58f;
    private const float LanceReach = 1600f;

    private readonly int _lanceCount = 4 + phase * 2;
    private int _launchedLances;
    private float _timeUntilLance;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        _timeUntilLance -= elapsedSeconds;
        if (_timeUntilLance > 0f)
        {
            return false;
        }

        if (_launchedLances == _lanceCount)
        {
            return true;
        }

        var direction = Vector2.FromAngle(boss.Random.NextSingle() * Mathf.Pi);
        boss.Hazards.Add(new LineBlastHazard(
            target.GlobalPosition - direction * LanceReach,
            target.GlobalPosition + direction * LanceReach,
            LanceWidth,
            WarningSeconds,
            boss.Traits.LineDamage,
            boss.SignatureColor));
        _launchedLances++;
        _timeUntilLance = _launchedLances == _lanceCount ? WarningSeconds : LanceInterval;
        return false;
    }
}
