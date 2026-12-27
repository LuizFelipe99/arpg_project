using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroBowString(float X, float Middle, float HalfHeight, float Pull)
{
    private const float DepthLoss = 0.45f;

    public Vector2 RestPoint => new(X, Middle);

    public Vector2 TopTip => new(X, Middle - HalfHeight);

    public Vector2 BottomTip => new(X, Middle + HalfHeight);

    public Vector2 FindNock(float draw, HeroView view)
    {
        return RestPoint + Vector2.Left * Pull * draw * (1f - DepthLoss * Mathf.Abs(view.Front));
    }
}
