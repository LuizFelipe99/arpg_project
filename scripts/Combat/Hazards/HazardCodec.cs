using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat.Hazards;

public static class HazardCodec
{
    private const int MaximumPoints = 64;

    public static IHazard? Decode(HazardMessage message, ZoneLayout layout)
    {
        var isValid = message.Points.Length <= MaximumPoints
            && message.Points.All(point => point.IsFinite())
            && message.Numbers.All(float.IsFinite);
        return isValid ? Build(message, layout) : null;
    }

    private static IHazard? Build(HazardMessage message, ZoneLayout layout)
    {
        var points = message.Points;
        var numbers = message.Numbers;
        return message.Kind switch
        {
            HazardKind.Blast when Has(message, 1, 3) => new BlastHazard(points[0], numbers[0], numbers[1], numbers[2]),
            HazardKind.Blizzard when Has(message, 1, 2) => new BlizzardHazard(points, numbers[0], numbers[1]),
            HazardKind.Cataclysm when Has(message, 0, 3) => new CataclysmHazard(points, numbers[0], numbers[1], numbers[2]),
            HazardKind.GlacialGaze when Has(message, 1, 2) => new GlacialGazeHazard(layout, points[0], numbers[0], numbers[1]),
            HazardKind.ChargePath when Has(message, 2, 2) => new ChargePathHazard(points[0], points[1], numbers[0], numbers[1]),
            HazardKind.LineBlast when Has(message, 2, 3) =>
                new LineBlastHazard(points[0], points[1], numbers[0], numbers[1], numbers[2], message.Tint),
            HazardKind.Orb when Has(message, 2, 2) => new OrbHazard(points[0], points[1], numbers[0], numbers[1], message.Tint),
            HazardKind.TidalWave when Has(message, 2, 2) =>
                new TidalWaveHazard(new Rect2(points[0], points[1]), message.Flag, numbers[0], numbers[1]),
            HazardKind.Whirlpool when Has(message, 1, 2) => new WhirlpoolHazard(points[0], numbers[0], numbers[1]),
            HazardKind.SeismicLeap when Has(message, 1, 5) =>
                new SeismicLeapHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3], numbers[4]),
            HazardKind.Stalactite when Has(message, 1, 4) =>
                new StalactiteHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.Shockwave when Has(message, 1, 4) =>
                new ShockwaveHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            _ => null
        };
    }

    private static bool Has(HazardMessage message, int pointCount, int numberCount)
    {
        return message.Points.Length >= pointCount && message.Numbers.Length >= numberCount;
    }
}
