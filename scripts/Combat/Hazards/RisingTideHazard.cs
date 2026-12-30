using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class RisingTideHazard(Vector2 center, Vector2 inwardDirection, float coverage, float tickDamage) : IHazard
{
    public const float WarningSeconds = 1.3f;
    public const float RisingSeconds = 5f;

    private const float HoldSeconds = 3.2f;
    private const float RecedingSeconds = 1.6f;
    private const float TickSeconds = 0.5f;
    private const float WaterSlow = 0.35f;
    private const float FoamSpacing = 44f;

    private static readonly Color WaterColor = new(0.1f, 0.42f, 0.58f);
    private static readonly Color FoamColor = new(0.82f, 0.97f, 1f);

    private readonly float _reach = Mathf.Abs(inwardDirection.Dot(BossArena.Radii));
    private readonly float _breadth = Mathf.Abs(inwardDirection.Orthogonal().Dot(BossArena.Radii));
    private float _elapsedSeconds;
    private float _secondsUntilTick;

    private float WaterLevel
    {
        get
        {
            var activeSeconds = _elapsedSeconds - WarningSeconds;
            if (activeSeconds <= RisingSeconds + HoldSeconds)
            {
                return Mathf.Clamp(activeSeconds / RisingSeconds, 0f, 1f);
            }

            return 1f - Mathf.Clamp((activeSeconds - RisingSeconds - HoldSeconds) / RecedingSeconds, 0f, 1f);
        }
    }

    private bool IsReceding => _elapsedSeconds > WarningSeconds + RisingSeconds + HoldSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        _secondsUntilTick -= elapsedSeconds;
        if (_secondsUntilTick <= 0f && !IsReceding)
        {
            _secondsUntilTick = TickSeconds;
            field.HitPlayers(tickDamage, WaterSlow, player => IsUnderwater(player.GlobalPosition));
        }

        return IsReceding && WaterLevel <= 0f;
    }

    public void Draw(HazardField field)
    {
        var limit = FindShore(1f);
        var side = inwardDirection.Orthogonal() * _breadth;
        field.DrawDashedLine(limit - side, limit + side, new Color(HazardField.SafeColor, 0.9f), 4f, 22f);
        if (WaterLevel <= 0f)
        {
            field.DrawColoredPolygon(CreateArea(1f), new Color(HazardField.WarningColor, 0.12f));
            return;
        }

        field.DrawColoredPolygon(CreateArea(WaterLevel), new Color(WaterColor, IsReceding ? 0.3f : 0.55f));
        var shore = FindShore(WaterLevel);
        for (var offset = -_breadth; offset <= _breadth; offset += FoamSpacing)
        {
            var sway = Mathf.Sin(_elapsedSeconds * 3f + offset * 0.03f) * 9f;
            field.DrawCircle(
                shore + inwardDirection.Orthogonal() * offset + inwardDirection * sway, 13f, new Color(FoamColor, 0.75f));
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.RisingTide, [center, inwardDirection], coverage, tickDamage);

    private bool IsUnderwater(Vector2 position)
    {
        return WaterLevel > 0f && (position - FindShore(WaterLevel)).Dot(inwardDirection) < 0f;
    }

    private Vector2 FindShore(float level)
    {
        return center - inwardDirection * _reach + inwardDirection * _reach * 2f * coverage * level;
    }

    private Vector2[] CreateArea(float level)
    {
        var side = inwardDirection.Orthogonal() * _breadth;
        var edge = center - inwardDirection * _reach;
        var shore = FindShore(level);
        return [edge - side, edge + side, shore + side, shore - side];
    }
}
