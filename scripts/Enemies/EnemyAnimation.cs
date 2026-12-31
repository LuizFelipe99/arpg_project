namespace ArpgBase.Enemies;

public sealed record AnimationTrack(int Row, int FrameCount, float FramesPerSecond);

public sealed record EnemyAnimation(
    int ColumnCount,
    int RowCount,
    int BodyHeight,
    AnimationTrack Idle,
    AnimationTrack Run,
    AnimationTrack Attack,
    AnimationTrack Death,
    string? EliteTexturePath = null,
    AnimationTrack? RunDown = null,
    AnimationTrack? RunUp = null,
    string? SheetPath = null,
    float Density = EnemyAnimation.StandardDensity)
{
    public const float StandardDensity = 4f;
}
