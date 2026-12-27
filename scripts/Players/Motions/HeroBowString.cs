using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroBowString(float X, float Middle, float HalfHeight)
{
    public Vector2 FindMiddle(HeroGrip grip, bool isEdgeOn) => new(isEdgeOn ? grip.X : X, Middle);
}
