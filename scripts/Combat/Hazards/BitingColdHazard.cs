using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class BitingColdHazard(
    IReadOnlyList<Vector2> fires, float warmRadius, float secondsToFreeze, float damage, float frozenSeconds) : IHazard
{
    private const float SecondsToWarm = 1.6f;
    private const float WhiteoutMultiplier = 2.6f;
    private const float SnuffDistance = 40f;
    private const float GaugeRadius = 34f;
    private const float GaugeWidth = 6f;
    private const float VisibleCold = 0.02f;

    private static readonly Color FireColor = new(1f, 0.6f, 0.22f);
    private static readonly Color LogColor = new(0.24f, 0.14f, 0.09f);
    private static readonly Color StoneColor = new(0.42f, 0.47f, 0.56f);
    private static readonly Color ColdColor = new(0.55f, 0.88f, 1f);

    private readonly Dictionary<Player, float> _coldByPlayer = [];
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        var freezingRate = (field.IsWhiteout ? WhiteoutMultiplier : 1f) / secondsToFreeze;
        foreach (var player in field.FindLivingPlayers())
        {
            var change = IsWarm(field, player.GlobalPosition) ? -1f / SecondsToWarm : freezingRate;
            _coldByPlayer[player] = Mathf.Clamp(_coldByPlayer.GetValueOrDefault(player) + change * elapsedSeconds, 0f, 1f);
        }

        field.StrikeAndParalyzePlayers(damage, frozenSeconds, player => _coldByPlayer[player] >= 1f);
        foreach (var player in _coldByPlayer.Keys.Where(player => _coldByPlayer[player] >= 1f || !player.IsAlive).ToList())
        {
            field.Effects.EmitBurst(player.GlobalPosition, ColdColor, 16, 190f);
            _coldByPlayer[player] = 0f;
        }

        return !field.HasLivingBoss;
    }

    public void Draw(HazardField field)
    {
        foreach (var fire in fires)
        {
            DrawFire(field, fire, IsLit(field, fire));
        }

        foreach (var player in field.FindLivingPlayers())
        {
            DrawGauge(field, player.GlobalPosition, _coldByPlayer.GetValueOrDefault(player));
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.BitingCold, [.. fires], warmRadius, secondsToFreeze, damage, frozenSeconds);

    private static bool IsLit(HazardField field, Vector2 fire) => !field.HasMinionAt(fire, SnuffDistance);

    private bool IsWarm(HazardField field, Vector2 position)
    {
        return fires.Any(fire => fire.DistanceTo(position) <= warmRadius && IsLit(field, fire));
    }

    private void DrawFire(HazardField field, Vector2 fire, bool isLit)
    {
        if (isLit)
        {
            var glow = 0.13f + 0.03f * Mathf.Sin(_elapsedSeconds * 5f + fire.X);
            field.DrawCircle(fire, warmRadius, new Color(FireColor, glow));
            field.DrawArc(fire, warmRadius, 0f, Mathf.Tau, 48, new Color(FireColor, 0.75f), 3f);
        }

        field.DrawCircle(fire, 24f, StoneColor.Darkened(0.35f));
        field.DrawCircle(fire, 18f, LogColor);
        if (!isLit)
        {
            return;
        }

        var sway = Mathf.Sin(_elapsedSeconds * 9f + fire.Y) * 3f;
        DrawFlame(field, fire, 17f, 44f, sway, FireColor.Darkened(0.15f));
        DrawFlame(field, fire, 11f, 30f, sway * 0.7f, FireColor.Lightened(0.25f));
        DrawFlame(field, fire, 6f, 17f, sway * 0.4f, new Color(1f, 0.95f, 0.75f));
    }

    private static void DrawFlame(HazardField field, Vector2 fire, float halfWidth, float height, float sway, Color color)
    {
        Vector2[] outline =
        [
            fire + new Vector2(-halfWidth, 0f),
            fire + new Vector2(-halfWidth * 0.7f, -height * 0.45f),
            fire + new Vector2(sway, -height),
            fire + new Vector2(halfWidth * 0.7f, -height * 0.45f),
            fire + new Vector2(halfWidth, 0f),
            fire + new Vector2(0f, halfWidth * 0.5f)
        ];
        field.DrawColoredPolygon(outline, color);
    }

    private static void DrawGauge(HazardField field, Vector2 position, float cold)
    {
        if (cold <= VisibleCold)
        {
            return;
        }

        var start = -Mathf.Pi / 2f;
        field.DrawArc(position, GaugeRadius, 0f, Mathf.Tau, 40, new Color(0.02f, 0.05f, 0.12f, 0.6f), GaugeWidth);
        field.DrawArc(position, GaugeRadius, start, start + Mathf.Tau * cold, 40, ColdColor.Lerp(Colors.White, cold), GaugeWidth);
    }
}
