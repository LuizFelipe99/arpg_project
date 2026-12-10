using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public sealed class MotionPlayback
{
    private const double DelaySeconds = 0.12d;
    private const double MaximumDriftSeconds = 0.5d;
    private const double DriftCorrectionPerSecond = 2d;
    private const int MaximumSampleCount = 40;
    private const float TeleportDistance = 260f;

    private readonly List<MotionSample> _samples = [];

    private double _playbackSeconds;

    public bool HasStarted => _samples.Count > 0;
    public PlayerMotion Motion { get; private set; }
    public Vector2 Velocity { get; private set; }

    public void Add(double sentSeconds, PlayerMotion motion)
    {
        if (!HasStarted)
        {
            _playbackSeconds = sentSeconds - DelaySeconds;
            Motion = motion;
        }

        if (HasStarted && sentSeconds <= _samples[^1].SentSeconds)
        {
            return;
        }

        _samples.Add(new MotionSample(sentSeconds, motion));
        if (_samples.Count > MaximumSampleCount)
        {
            _samples.RemoveAt(0);
        }
    }

    public void Advance(double elapsedSeconds)
    {
        if (!HasStarted)
        {
            return;
        }

        AdvanceClock(elapsedSeconds);
        while (_samples.Count > 1 && _samples[1].SentSeconds <= _playbackSeconds)
        {
            _samples.RemoveAt(0);
        }

        if (_samples.Count == 1 || _playbackSeconds <= _samples[0].SentSeconds)
        {
            Motion = _samples[0].Motion;
            Velocity = Vector2.Zero;
            return;
        }

        Blend(_samples[0], _samples[1]);
    }

    private void AdvanceClock(double elapsedSeconds)
    {
        _playbackSeconds += elapsedSeconds;
        var drift = _samples[^1].SentSeconds - DelaySeconds - _playbackSeconds;
        _playbackSeconds += Math.Abs(drift) > MaximumDriftSeconds
            ? drift
            : drift * Math.Min(1d, DriftCorrectionPerSecond * elapsedSeconds);
    }

    private void Blend(MotionSample previous, MotionSample next)
    {
        var offset = next.Motion.Position - previous.Motion.Position;
        if (offset.Length() > TeleportDistance)
        {
            Motion = next.Motion;
            Velocity = Vector2.Zero;
            return;
        }

        var intervalSeconds = next.SentSeconds - previous.SentSeconds;
        var progress = (float)((_playbackSeconds - previous.SentSeconds) / intervalSeconds);
        Velocity = offset / (float)intervalSeconds;
        Motion = previous.Motion with
        {
            Position = previous.Motion.Position + offset * progress,
            AimAngle = Mathf.LerpAngle(previous.Motion.AimAngle, next.Motion.AimAngle, progress),
            LiftRatio = Mathf.Lerp(previous.Motion.LiftRatio, next.Motion.LiftRatio, progress)
        };
    }

    private readonly record struct MotionSample(double SentSeconds, PlayerMotion Motion);
}
