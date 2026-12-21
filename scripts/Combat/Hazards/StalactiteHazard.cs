using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class StalactiteHazard(Vector2 position, float impactRadius, float delay, float damage, float rockRadius) : IHazard
{
    private const float FallSeconds = 0.45f;
    private const float FallHeight = 260f;
    private const float MaximumRockSeconds = 45f;

    private static readonly Color RockColor = new(0.42f, 0.36f, 0.32f);
    private static readonly Color RockLightColor = new(0.62f, 0.55f, 0.48f);
    private static readonly Color RockShadeColor = new(0.22f, 0.18f, 0.16f);

    private readonly HazardRock _rock = new(position, rockRadius);
    private float _elapsedSeconds;
    private bool _hasLanded;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        if (!_hasLanded)
        {
            Land(field);
            return false;
        }

        return !field.HasRock(_rock) || _elapsedSeconds >= delay + MaximumRockSeconds;
    }

    private void Land(HazardField field)
    {
        _hasLanded = true;
        field.Effects.EmitBurst(position, HazardField.RockDustColor, 16, impactRadius * 3f);
        field.HitPlayers(damage, 0f, player => player.GlobalPosition.DistanceTo(position) <= impactRadius);
        field.PlaceRock(_rock);
    }

    public void Draw(HazardField field)
    {
        if (_hasLanded)
        {
            DrawRock(field, position);
            return;
        }

        var progress = Mathf.Clamp(_elapsedSeconds / delay, 0f, 1f);
        field.DrawCircle(position, impactRadius, new Color(HazardField.WarningColor, 0.12f));
        field.DrawCircle(position, impactRadius * progress, new Color(0f, 0f, 0f, 0.3f));
        field.DrawArc(position, impactRadius, 0f, Mathf.Tau, 32, new Color(HazardField.WarningColor, 0.9f), 2.5f);
        var fallProgress = Mathf.Clamp((_elapsedSeconds - (delay - FallSeconds)) / FallSeconds, 0f, 1f);
        if (fallProgress > 0f)
        {
            DrawRock(field, position + Vector2.Up * FallHeight * (1f - fallProgress * fallProgress));
        }
    }

    private void DrawRock(HazardField field, Vector2 center)
    {
        var radius = rockRadius;
        Vector2[] outline =
        [
            center + new Vector2(-radius, radius * 0.35f),
            center + new Vector2(-radius * 0.8f, -radius * 0.7f),
            center + new Vector2(-radius * 0.2f, -radius * 1.25f),
            center + new Vector2(radius * 0.55f, -radius * 0.95f),
            center + new Vector2(radius, -radius * 0.1f),
            center + new Vector2(radius * 0.75f, radius * 0.45f)
        ];
        field.DrawSetTransform(center + new Vector2(0f, radius * 0.4f), 0f, new Vector2(1f, 0.4f));
        field.DrawCircle(Vector2.Zero, radius * 1.05f, new Color(0f, 0f, 0f, 0.35f));
        field.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        field.DrawColoredPolygon(outline, RockColor);
        field.DrawColoredPolygon([outline[1], outline[2], outline[3], center], RockLightColor);
        field.DrawColoredPolygon([outline[4], outline[5], outline[0], center], RockShadeColor);
        field.DrawPolyline([.. outline, outline[0]], new Color(0.1f, 0.08f, 0.07f), 2f);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.Stalactite, [position], impactRadius, delay, damage, rockRadius);
}
