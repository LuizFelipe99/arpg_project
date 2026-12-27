using Godot;

namespace ArpgBase.Players.Motions;

public sealed class HeroMotionPlayback
{
    private const float BlendSeconds = 0.06f;
    private const float UninterruptedShare = 0.6f;

    private HeroMotion? _motion;
    private HeroMotion? _whirl;
    private HeroPose _blendStart = HeroPose.Rest;
    private float _seconds;
    private float _elapsedSeconds;
    private float _blendedSeconds = BlendSeconds;
    private float _whirlSecondsLeft;
    private float _whirlElapsedSeconds;
    private bool _isSkill;

    public HeroPose Pose { get; private set; } = HeroPose.Rest;
    public float SkillSeconds { get; private set; }
    public float? WhirlAngle { get; private set; }
    public float LeapHeight => _motion is { IsLeap: true } leap ? leap.LeapHeight : 1f;
    public float SigilStrength => _motion is { HasSigil: true } ? CastStrength : 0f;
    public float GlowStrength => _motion is { HasGlow: true } ? CastStrength : 0f;
    public bool IsActing => _motion is not null || WhirlAngle is not null;
    public bool HasTrail => WhirlAngle is not null || _motion is { HasTrail: true };

    private float CastStrength => _isSkill ? Mathf.Sin(Mathf.Clamp(Progress, 0f, 1f) * Mathf.Pi) : 0f;

    private float Progress => _seconds > 0f ? _elapsedSeconds / _seconds : 1f;

    public void PlaySkill(HeroMotion motion, float seconds, float aimAngle)
    {
        SkillSeconds = seconds;
        if (motion.IsWhirl)
        {
            Whirl(motion, seconds, aimAngle);
            return;
        }

        Play(motion, seconds);
        _isSkill = true;
    }

    public void PlayAttack(HeroMotion motion, float seconds)
    {
        if (_isSkill && _motion is not null && Progress < UninterruptedShare)
        {
            return;
        }

        Play(motion, seconds);
        _isSkill = false;
    }

    public void FitLeap(float leapSeconds)
    {
        if (_motion is not { IsLeap: true } leap)
        {
            return;
        }

        _seconds = leapSeconds / leap.LeapShare;
        SkillSeconds = _seconds;
    }

    public void Stop()
    {
        _motion = null;
        _whirl = null;
        WhirlAngle = null;
        Pose = HeroPose.Rest;
        _blendedSeconds = BlendSeconds;
    }

    public void Advance(float elapsedSeconds, float aimAngle)
    {
        AdvanceWhirl(elapsedSeconds, aimAngle);
        AdvanceMotion(elapsedSeconds);
        _blendedSeconds = Math.Min(BlendSeconds, _blendedSeconds + elapsedSeconds);
        Pose = HeroPose.Blend(_blendStart, FindTargetPose(), _blendedSeconds / BlendSeconds);
    }

    private void Play(HeroMotion motion, float seconds)
    {
        StartBlend();
        _motion = motion;
        _elapsedSeconds = 0f;
        _seconds = seconds;
    }

    private void Whirl(HeroMotion motion, float seconds, float aimAngle)
    {
        if (WhirlAngle is null)
        {
            StartBlend();
            WhirlAngle = aimAngle;
            _whirlElapsedSeconds = 0f;
        }

        _whirl = motion;
        _whirlSecondsLeft = seconds;
    }

    private void StartBlend()
    {
        _blendStart = Pose.Unwind();
        _blendedSeconds = 0f;
    }

    private void AdvanceMotion(float elapsedSeconds)
    {
        if (_motion is null)
        {
            return;
        }

        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < _seconds)
        {
            return;
        }

        StartBlend();
        _motion = null;
    }

    private void AdvanceWhirl(float elapsedSeconds, float aimAngle)
    {
        if (_whirl is null || WhirlAngle is not { } angle)
        {
            return;
        }

        var step = _whirl.TurnsPerSecond * Mathf.Tau * elapsedSeconds;
        _whirlSecondsLeft -= elapsedSeconds;
        _whirlElapsedSeconds += elapsedSeconds;
        var angleToAim = Mathf.PosMod(aimAngle - angle, Mathf.Tau);
        if (_whirlSecondsLeft > 0f || angleToAim > step)
        {
            WhirlAngle = Mathf.PosMod(angle + step, Mathf.Tau);
            return;
        }

        StartBlend();
        _whirl = null;
        WhirlAngle = null;
    }

    private HeroPose FindTargetPose()
    {
        if (_motion is not null)
        {
            return _motion.Sample(Progress);
        }

        return _whirl?.Sample(Mathf.PosMod(_whirlElapsedSeconds / _whirl.Seconds, 1f)) ?? HeroPose.Rest;
    }
}
