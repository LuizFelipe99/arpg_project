namespace ArpgBase.Players;

public sealed class PortalChannel
{
    private float _durationSeconds;
    private float _elapsedSeconds;
    private Action? _complete;

    public bool IsActive => _complete is not null;
    public float Progress => _durationSeconds <= 0f ? 0f : Math.Clamp(_elapsedSeconds / _durationSeconds, 0f, 1f);

    public void Begin(float durationSeconds, Action complete)
    {
        _durationSeconds = durationSeconds;
        _elapsedSeconds = 0f;
        _complete = complete;
    }

    public void Advance(float elapsedSeconds)
    {
        if (_complete is not { } complete)
        {
            return;
        }

        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < _durationSeconds)
        {
            return;
        }

        _complete = null;
        complete();
    }

    public bool Cancel()
    {
        if (_complete is null)
        {
            return false;
        }

        _complete = null;
        return true;
    }
}
