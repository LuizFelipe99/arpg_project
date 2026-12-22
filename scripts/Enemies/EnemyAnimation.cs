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
    int? EliteRowCount = null)
{
    public EnemyAnimation ForTexture(bool isEliteTexture)
    {
        return isEliteTexture ? this with { RowCount = EliteRowCount ?? RowCount, RunDown = null, RunUp = null } : this;
    }
}
