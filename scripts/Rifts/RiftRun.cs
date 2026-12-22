namespace ArpgBase.Rifts;

public sealed class RiftRun(RiftPlan plan)
{
    private int _progressPoints;
    private int _requiredPoints;
    private int _pointsPerMonster = 1;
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

    public int? RemainingMonsters => _requiredPoints > 0
        ? (int)MathF.Ceiling(Math.Max(0, _requiredPoints - _progressPoints) / (float)_pointsPerMonster)
        : null;

    public int PointsPerElite { get; private set; } = 1;

    public void Require(int points, int pointsPerMonster, int pointsPerElite)
    {
        _requiredPoints = Math.Max(1, points);
        _pointsPerMonster = Math.Max(1, pointsPerMonster);
        PointsPerElite = Math.Max(1, pointsPerElite);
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

    public int DeathCount { get; private set; }

    public void ApplyDeathPenalty()
    {
        if (IsCompleted)
        {
            return;
        }

        DeathCount++;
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
