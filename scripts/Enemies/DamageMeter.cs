namespace ArpgBase.Enemies;

public sealed class DamageMeter
{
    private const float IdleSecondsUntilReset = 10f;
    private const float MinimumMeasuredSeconds = 1f;

    private float _elapsedSeconds;
    private float _lastHitAt;

    public bool IsFinished { get; private set; } = true;
    public float TotalDamage { get; private set; }
    public float MeasuredSeconds => IsFinished ? _lastHitAt : _elapsedSeconds;
    public float DamagePerSecond => TotalDamage / Math.Max(MinimumMeasuredSeconds, MeasuredSeconds);
    public bool HasMeasurement => TotalDamage > 0f;

    public void Register(float damage)
    {
        if (IsFinished)
        {
            IsFinished = false;
            _elapsedSeconds = 0f;
            TotalDamage = 0f;
        }

        _lastHitAt = _elapsedSeconds;
        TotalDamage += damage;
    }

    public void Advance(float elapsedSeconds)
    {
        if (IsFinished)
        {
            return;
        }

        _elapsedSeconds += elapsedSeconds;
        IsFinished = _elapsedSeconds - _lastHitAt >= IdleSecondsUntilReset;
    }
}
