using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class WhirlpoolHazard(Vector2 center, float duration, float pullSpeed) : IHazard
{
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        field.PullPlayers(player => player.GlobalPosition.DirectionTo(center) * pullSpeed);
        return _elapsedSeconds >= duration;
    }

    public void Draw(HazardField field)
    {
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Whirlpool, [center], duration, pullSpeed);
}
