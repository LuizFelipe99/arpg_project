namespace ArpgBase.Rifts;

public sealed class RiftRun(RiftPlan plan)
{
    private int _progressPoints;
    private int _requiredPoints;
    private float _synchronizedProgress;
    private bool _hasAnnouncedTimeOut;

    public event Action? GuardianAwakened;
    public event Action? TimeRanOut;

    public RiftPlan Plan { get; } = plan;
    public RiftPhase Phase { get; private set; } = RiftPhase.Hunting;
    public float ElapsedSeconds { get; private set; }
    public bool IsOverTime => ElapsedSeconds > Plan.TimeLimitSeconds;
    public float RemainingSeconds => Math.Max(0f, Plan.TimeLimitSeconds - ElapsedSeconds);
    public bool WasCompletedInTime { get; private set; }
    public bool IsCompleted => Phase == RiftPhase.Completed;

    public float Progress => _requiredPoints > 0
        ? Math.Min(1f, _progressPoints / (float)_requiredPoints)
        : _synchronizedProgress;

    public void Require(int points)
    {
        _requiredPoints = Math.Max(1, points);
    }

    public void Tick(float elapsedSeconds)
    {
        if (IsCompleted)
        {
            return;
        }

        ElapsedSeconds += elapsedSeconds;
        AnnounceTimeOutOnce();
    }

    public void AddProgress(int points)
    {
        if (Phase != RiftPhase.Hunting || _requiredPoints <= 0)
        {
            return;
        }

        _progressPoints += points;
        if (_progressPoints < _requiredPoints)
        {
            return;
        }

        AwakenGuardian();
    }

    public void ApplyDeathPenalty()
    {
        if (IsCompleted)
        {
            return;
        }

        ElapsedSeconds += Plan.DeathPenaltySeconds;
        AnnounceTimeOutOnce();
    }

    public void Synchronize(RiftSnapshot snapshot)
    {
        if (IsCompleted || snapshot.Seed != Plan.Seed)
        {
            return;
        }

        _synchronizedProgress = Math.Clamp(snapshot.Progress, 0f, 1f);
        ElapsedSeconds = Math.Max(0f, snapshot.ElapsedSeconds);
        AnnounceTimeOutOnce();
        if (snapshot.IsGuardianAwake && Phase == RiftPhase.Hunting)
        {
            AwakenGuardian();
        }
    }

    public RiftSnapshot CreateSnapshot()
    {
        return new RiftSnapshot(Plan.Seed, Progress, ElapsedSeconds, Phase != RiftPhase.Hunting);
    }

    public void Complete()
    {
        if (IsCompleted)
        {
            return;
        }

        WasCompletedInTime = !IsOverTime;
        Phase = RiftPhase.Completed;
    }

    private void AwakenGuardian()
    {
        Phase = RiftPhase.GuardianAwake;
        GuardianAwakened?.Invoke();
    }

    private void AnnounceTimeOutOnce()
    {
        if (_hasAnnouncedTimeOut || !IsOverTime)
        {
            return;
        }

        _hasAnnouncedTimeOut = true;
        TimeRanOut?.Invoke();
    }
}
