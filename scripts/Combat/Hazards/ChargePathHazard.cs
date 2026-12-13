using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class ChargePathHazard(Vector2 origin, Vector2 destination, float width, float duration) : IHazard
{
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= duration;
    }

    public void Draw(HazardField field)
    {
        var opacity = 0.18f + 0.3f * _elapsedSeconds / duration;
        field.DrawLine(origin, destination, new Color(HazardField.WarningColor, opacity), width);
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.ChargePath, [origin, destination], width, duration);
}
