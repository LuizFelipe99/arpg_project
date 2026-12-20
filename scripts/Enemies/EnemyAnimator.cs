using Godot;

namespace ArpgBase.Enemies;

public sealed class EnemyAnimator
{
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

    public void UpdateMovement(bool isMoving, float speedMultiplier)
    {
        _speedMultiplier = speedMultiplier;
        if (IsAttacking)
        {
            return;
        }

        Play(isMoving ? _animation.Run : _animation.Idle);
    }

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
