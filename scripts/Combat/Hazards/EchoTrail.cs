using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class EchoTrail(float rememberedSeconds)
{
    private readonly record struct Footprint(float Seconds, Vector2 Position);

    private readonly List<Footprint> _footprints = [];
    private float _elapsedSeconds;

    public void Record(Vector2 position, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        _footprints.Add(new Footprint(_elapsedSeconds, position));
        var expiredCount = _footprints.FindIndex(footprint => footprint.Seconds >= _elapsedSeconds - rememberedSeconds);
        _footprints.RemoveRange(0, Math.Max(0, expiredCount - 1));
    }

    public Vector2? FindPosition(float delaySeconds)
    {
        var moment = _elapsedSeconds - delaySeconds;
        if (moment < 0f || _footprints.Count == 0)
        {
            return null;
        }

        var index = _footprints.FindIndex(footprint => footprint.Seconds >= moment);
        return _footprints[index < 0 ? ^1 : index].Position;
    }
}
