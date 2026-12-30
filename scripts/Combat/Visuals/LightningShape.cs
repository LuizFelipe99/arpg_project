using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed class LightningShape
{
    private const float SegmentLength = 13f;
    private const float WideBend = 15f;
    private const float FineBend = 5f;
    private const int BranchCount = 3;
    private const float BranchLength = 0.24f;
    private const float BranchAngle = 0.65f;
    private const float RedrawRatio = 0.6f;

    private static readonly (float Width, float Opacity)[] GlowStrokes = [(17f, 0.16f), (9f, 0.38f)];

    private readonly Vector2[][] _firstStrike;
    private readonly Vector2[][] _secondStrike;

    private LightningShape(Vector2[][] firstStrike, Vector2[][] secondStrike)
    {
        _firstStrike = firstStrike;
        _secondStrike = secondStrike;
    }

    public static LightningShape Create(Vector2 origin, Vector2 destination, RandomNumberGenerator random)
    {
        return new LightningShape(CreateStrike(origin, destination, random), CreateStrike(origin, destination, random));
    }

    public void Draw(CanvasItem canvas, ElementPalette palette, float remainingRatio, float strength)
    {
        var strike = remainingRatio > RedrawRatio ? _firstStrike : _secondStrike;
        var opacity = Mathf.Sqrt(remainingRatio) * strength;
        for (var pathIndex = 0; pathIndex < strike.Length; pathIndex++)
        {
            var scale = pathIndex == 0 ? 1f : 0.55f;
            foreach (var (width, strokeOpacity) in GlowStrokes)
            {
                canvas.DrawPolyline(strike[pathIndex], new Color(palette.Main, strokeOpacity * opacity), width * scale);
            }

            canvas.DrawPolyline(strike[pathIndex], new Color(palette.Core, opacity), 3.4f * scale, true);
        }

        EffectSheets.ElectricBurst.PaintOnce(
            canvas, EffectSheet.Around(strike[0][^1], 34f), 1f - remainingRatio, palette, strength);
    }

    private static Vector2[][] CreateStrike(Vector2 origin, Vector2 destination, RandomNumberGenerator random)
    {
        var trunk = CreatePath(origin, destination, random, 1f);
        var paths = new Vector2[BranchCount + 1][];
        paths[0] = trunk;
        var branchLength = origin.DistanceTo(destination) * BranchLength;
        for (var branchIndex = 1; branchIndex <= BranchCount; branchIndex++)
        {
            var start = trunk[random.RandiRange(1, trunk.Length - 1)];
            var side = random.Randf() < 0.5f ? -BranchAngle : BranchAngle;
            var end = start + origin.DirectionTo(destination).Rotated(side) * branchLength * random.RandfRange(0.5f, 1f);
            paths[branchIndex] = CreatePath(start, end, random, 0.6f);
        }

        return paths;
    }

    private static Vector2[] CreatePath(Vector2 start, Vector2 end, RandomNumberGenerator random, float bendScale)
    {
        var segmentCount = Math.Max(3, Mathf.CeilToInt(start.DistanceTo(end) / SegmentLength));
        var normal = start.DirectionTo(end).Orthogonal();
        var points = new Vector2[segmentCount + 1];
        var bend = 0f;
        for (var pointIndex = 0; pointIndex <= segmentCount; pointIndex++)
        {
            var along = (float)pointIndex / segmentCount;
            bend = pointIndex % 3 == 0 ? random.RandfRange(-WideBend, WideBend) : bend * 0.6f;
            var offset = (bend + random.RandfRange(-FineBend, FineBend)) * bendScale * Mathf.Min(1f, Mathf.Sin(along * Mathf.Pi) * 2f);
            points[pointIndex] = start.Lerp(end, along) + normal * offset;
        }

        return points;
    }
}
