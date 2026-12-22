using Godot;

namespace ArpgBase.Enemies;

public sealed class EnemyAnimator
{
    private const float VerticalDominance = 1.15f;

    private Sprite2D _body = null!;
    private EnemyAnimation _animation = null!;
    private AnimationTrack _track = null!;
    private float _elapsedFrames;
    private float _speedMultiplier = 1f;
    private Vector2I _shownFrame = new(-1, -1);

    private bool IsAttacking => _track == _animation.Attack;

    public void Initialize(Sprite2D body, EnemyAnimation animation)
    {
        _body = body;
        _animation = animation;
        _track = animation.Idle;
        _elapsedFrames = GD.Randf() * _track.FrameCount;
        body.Hframes = animation.ColumnCount;
        body.Vframes = animation.RowCount;
        ShowFrame();
    }

    public void UpdateMovement(Vector2 velocity, bool isMoving, float speedMultiplier)
    {
        _speedMultiplier = speedMultiplier;
        if (IsAttacking)
        {
            return;
        }

        if (!isMoving)
        {
            Play(_animation.Idle);
            return;
        }

        PlayRun(FindRunTrack(velocity));
    }

    private AnimationTrack FindRunTrack(Vector2 velocity)
    {
        if (Mathf.Abs(velocity.Y) < Mathf.Abs(velocity.X) * VerticalDominance)
        {
            return _animation.Run;
        }

        return (velocity.Y > 0f ? _animation.RunDown : _animation.RunUp) ?? _animation.Run;
    }

    private void PlayRun(AnimationTrack track)
    {
        if (_track == track)
        {
            return;
        }

        var isSwitchingRunDirection = IsRunning;
        _track = track;
        _elapsedFrames = isSwitchingRunDirection ? _elapsedFrames : 0f;
    }

    private bool IsRunning => _track == _animation.Run || _track == _animation.RunDown || _track == _animation.RunUp;

    public void PlayAttack()
    {
        _track = _animation.Attack;
        _elapsedFrames = 0f;
    }

    public void Advance(float elapsedSeconds)
    {
        _elapsedFrames += elapsedSeconds * _track.FramesPerSecond * _speedMultiplier;
        if (IsAttacking && _elapsedFrames >= _track.FrameCount)
        {
            Play(_animation.Idle);
        }

        ShowFrame();
    }

    private void Play(AnimationTrack track)
    {
        if (_track == track)
        {
            return;
        }

        _track = track;
        _elapsedFrames = 0f;
    }

    private void ShowFrame()
    {
        var frame = new Vector2I((int)_elapsedFrames % _track.FrameCount, _track.Row);
        if (frame == _shownFrame)
        {
            return;
        }

        _shownFrame = frame;
        _body.FrameCoords = frame;
    }
}
