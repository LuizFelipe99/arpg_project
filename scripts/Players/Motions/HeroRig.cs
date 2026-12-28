using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroRig(
    string SkinId,
    float ArmSegment,
    IReadOnlyList<IReadOnlyList<float[]>> Idle,
    IReadOnlyList<IReadOnlyList<float[]>> Walk)
{
    public float ArmLength => ArmSegment * 2f;

    public HeroShoulders GetShoulders(HeroView view, bool isWalking, int frameIndex)
    {
        var frames = (isWalking ? Walk : Idle)[view.Index];
        var points = frames[frameIndex % frames.Count];
        var near = new Vector2(points[0], points[1]);
        var far = new Vector2(points[2], points[3]);
        return view.IsMirrored ? new HeroShoulders(far, near) : new HeroShoulders(near, far);
    }
}
