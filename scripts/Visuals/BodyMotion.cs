using Godot;

namespace ArpgBase.Visuals;

public sealed class BodyMotion
{
    private const float LeanPerSpeed = 0.00055f;
    private const float MaximumLean = 0.13f;
    private const float HeavyScale = 3.2f;
    private const float BreathSpeed = 2.1f;
    private const float BreathDepth = 0.014f;
    private const float StridePerPixel = 0.042f;
    private const float StrideStretch = 0.014f;
    private const float TurnSpeed = 13f;
    private const float NarrowestTurn = 0.35f;
    private const float LungeSeconds = 0.34f;
    private const float WindupRatio = 0.35f;
    private const float WindupReach = -0.1f;
    private const float LungeReach = 0.24f;
    private const float LungeStretch = 0.07f;
    private const float RecoilPush = 2.4f;
    private const float RecoilReach = 34f;
    private const float RecoilLean = 0.9f;
    private const float MaximumRecoil = 0.16f;
    private const float RestSpeed = 20f;
    private const float WalkBlendSpeed = 8f;

    private readonly float _halfSize;
    private readonly float _weight;
    private readonly bool _isLiving;

    private Spring _lean = new(170f, 17f);
    private Spring _recoil = new(260f, 18f);
    private Vector2 _recoilDirection;
    private Vector2 _lungeDirection;
    private float _lungeSeconds = LungeSeconds;
    private float _clock = GD.Randf() * Mathf.Tau;
    private float _stride;
    private float _walk;
    private float _facing = 1f;

    public BodyMotion(float halfSize, float visualScale, bool isLiving)
    {
        _halfSize = halfSize;
        _weight = Mathf.Clamp(HeavyScale / Mathf.Max(visualScale, 1f), 0.45f, 1f);
        _isLiving = isLiving;
    }

    public bool FacesLeft => _facing < 0f;

    public void Strike(Vector2 direction)
    {
        _lungeDirection = direction;
        _lungeSeconds = 0f;
    }

    public void Recoil(Vector2 direction)
    {
        _recoilDirection = direction;
        if (_recoil.Value > MaximumRecoil * 0.5f)
        {
            return;
        }

        _recoil.Push(RecoilPush * _weight);
    }

    public BodyPose Advance(Vector2 velocity, bool facesLeft, float elapsedSeconds)
    {
        var speed = velocity.Length();
        _clock += elapsedSeconds;
        _stride += speed * StridePerPixel * _weight * elapsedSeconds;
        _lungeSeconds = Mathf.Min(LungeSeconds, _lungeSeconds + elapsedSeconds);
        _walk = Mathf.MoveToward(_walk, speed > RestSpeed ? 1f : 0f, WalkBlendSpeed * elapsedSeconds);
        _facing = Mathf.MoveToward(_facing, facesLeft ? -1f : 1f, TurnSpeed * elapsedSeconds);
        _lean.Advance(Mathf.Clamp(velocity.X * LeanPerSpeed, -MaximumLean, MaximumLean) * _weight, elapsedSeconds);
        _recoil.Advance(0f, elapsedSeconds);
        return CreatePose();
    }

    private BodyPose CreatePose()
    {
        var recoil = Mathf.Clamp(_recoil.Value, -MaximumRecoil, MaximumRecoil);
        var lunge = FindLunge();
        var stretch = 1f + FindBreath() + FindStrideStretch() - recoil + Mathf.Max(0f, lunge) * LungeStretch;
        var turn = Mathf.Lerp(NarrowestTurn, 1f, Mathf.Abs(_facing));
        var shift = _lungeDirection * lunge * _halfSize + _recoilDirection * recoil * RecoilReach;
        var lean = _lean.Value + _recoilDirection.X * recoil * RecoilLean;
        return new BodyPose(shift, lean, new Vector2((2f - stretch) * turn, stretch));
    }

    private float FindBreath()
    {
        return _isLiving ? Mathf.Sin(_clock * BreathSpeed) * BreathDepth * (1f - _walk) : 0f;
    }

    private float FindStrideStretch()
    {
        var landing = Mathf.Cos(_stride * 2f);
        return -landing * StrideStretch * _walk;
    }

    private float FindLunge()
    {
        var progress = _lungeSeconds / LungeSeconds;
        if (progress >= 1f)
        {
            return 0f;
        }

        return progress < WindupRatio
            ? WindupReach * Mathf.Sin(progress / WindupRatio * Mathf.Pi)
            : LungeReach * Mathf.Sin((progress - WindupRatio) / (1f - WindupRatio) * Mathf.Pi);
    }
}
