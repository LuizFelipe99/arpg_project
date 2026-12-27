using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroBowString(float X, float Middle, float HalfHeight, float Pull)
{
    public Vector2 RestPoint => new(X, Middle);

    public Vector2 TopTip => new(X, Middle - HalfHeight);

    public Vector2 BottomTip => new(X, Middle + HalfHeight);

    public Vector2 FindNock(float draw) => RestPoint + Vector2.Left * Pull * draw;
}
