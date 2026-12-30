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
            HazardKind.Eclipse when Has(message, 1, 3) => new EclipseHazard(points, numbers[0], numbers[1], numbers[2]),
            HazardKind.GlacialGaze when Has(message, 1, 2) => new GlacialGazeHazard(layout, points[0], numbers[0], numbers[1]),
            HazardKind.ChargePath when Has(message, 2, 2) => new ChargePathHazard(points[0], points[1], numbers[0], numbers[1]),
            HazardKind.LineBlast when Has(message, 2, 3) =>
                new LineBlastHazard(points[0], points[1], numbers[0], numbers[1], numbers[2], message.Tint),
            HazardKind.Orb when Has(message, 2, 2) => new OrbHazard(points[0], points[1], numbers[0], numbers[1], message.Tint),
            HazardKind.TidalWave when Has(message, 2, 2) =>
                new TidalWaveHazard(new Rect2(points[0], points[1]), message.Flag, numbers[0], numbers[1]),
            HazardKind.Whirlpool when Has(message, 1, 2) =>
                new WhirlpoolHazard(points[0], numbers[0], numbers[1], message.Tint),
            HazardKind.SeismicLeap when Has(message, 1, 5) =>
                new SeismicLeapHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3], numbers[4]),
            HazardKind.Stalactite when Has(message, 1, 4) =>
                new StalactiteHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.Shockwave when Has(message, 1, 4) =>
                new ShockwaveHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.VoidPool when Has(message, 1, 4) =>
                new VoidPoolHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.VoidClone when Has(message, 1, 4) =>
                new VoidCloneHazard(points, numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.Collapse when Has(message, 1, 3) =>
                new CollapseHazard(points, numbers[0], numbers[1], numbers[2]),
            HazardKind.PlagueCloud when Has(message, 1, 4) =>
                new PlagueCloudHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.SporeBurst when Has(message, 1, 3) =>
                new SporeBurstHazard(points, numbers[0], numbers[1], numbers[2]),
            HazardKind.Contagion when Has(message, 0, 4) =>
                new ContagionHazard(numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.Rewind when Has(message, 0, 4) =>
                new RewindHazard(numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.ClockHands when Has(message, 1, 5) =>
                new ClockHandsHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3], numbers[4]),
            HazardKind.Hourglass when Has(message, 1, 4) =>
                new HourglassHazard(points[0], Math.Clamp((int)numbers[0], 1, 12), numbers[1], numbers[2], numbers[3]),
            HazardKind.BurningGround when Has(message, 1, 4) =>
                new BurningGroundHazard(points, numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.FireBreath when Has(message, 1, 5) =>
                new FireBreathHazard(points[0], numbers[0], numbers[1], numbers[2], Math.Max(0.1f, numbers[3]), numbers[4]),
            HazardKind.RisingTide when Has(message, 2, 2) =>
                new RisingTideHazard(points[0], points[1].Normalized(), Mathf.Clamp(numbers[0], 0f, 1f), numbers[1]),
            HazardKind.TentacleGrab when Has(message, 1, 4) =>
                new TentacleGrabHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.BitingCold when Has(message, 1, 4) =>
                new BitingColdHazard(points, numbers[0], Math.Max(1f, numbers[1]), numbers[2], numbers[3]),
            HazardKind.Whiteout when Has(message, 0, 1) => new WhiteoutHazard(numbers[0]),
            HazardKind.CoolingTanks when Has(message, 1, 2) =>
                new CoolingTanksHazard(points, numbers[0], Math.Max(1f, numbers[1])),
            HazardKind.ForgeChain when Has(message, 2, 3) =>
                new ForgeChainHazard(points[0], points[1], numbers[0], numbers[1], numbers[2]),
            HazardKind.FurnaceRing when Has(message, 1, 4) =>
                new FurnaceRingHazard(points[0], numbers[0], numbers[1], numbers[2], numbers[3]),
            HazardKind.ShadowEcho when Has(message, 1, 3) =>
                new ShadowEchoHazard(points, Math.Clamp((int)numbers[0], 1, 3), numbers[1], numbers[2]),
            _ => null
        };
    }

    private static bool Has(HazardMessage message, int pointCount, int numberCount)
    {
        return message.Points.Length >= pointCount && message.Numbers.Length >= numberCount;
    }
}
