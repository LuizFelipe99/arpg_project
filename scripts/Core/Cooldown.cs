namespace ArpgBase.Core;

public sealed class Cooldown
{
    private float _duration = 1f;
    private float _remainingSeconds;

    public bool IsReady => _remainingSeconds <= 0f;
    public float RemainingSeconds => _remainingSeconds;
    public float RemainingRatio => _remainingSeconds / _duration;

    public void Start(float duration)
    {
        _duration = duration;
        _remainingSeconds = duration;
    }

    public void Advance(float elapsedSeconds)
    {
        _remainingSeconds = Math.Max(0f, _remainingSeconds - elapsedSeconds);
    }
}
