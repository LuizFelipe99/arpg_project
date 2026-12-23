using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class EclipseHazard(
    IReadOnlyList<Vector2> lights,
    float lightRadius,
    float delay,
    float damage) : IHazard
{
    private const float InitialDarkness = 0.25f;
    private const float FinalDarkness = 0.72f;

    private static readonly Color DarknessColor = new(0.03f, 0.01f, 0.07f);
    private static readonly Color LightColor = new(1f, 0.86f, 0.52f);
    private static readonly Color ShadowColor = new(0.62f, 0.32f, 1f);

    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        var bounds = field.Layout.Bounds;
        field.Effects.ShowExplosion(bounds.GetCenter(), bounds.Size.X / 2f, ElementPalette.FromColor(ShadowColor), true);
        field.HitPlayers(damage, 0f, IsInDarkness);
        return true;
    }

    public void Draw(HazardField field)
    {
        var progress = Mathf.Clamp(_elapsedSeconds / delay, 0f, 1f);
        field.DrawRect(field.Layout.Bounds, new Color(DarknessColor, Mathf.Lerp(InitialDarkness, FinalDarkness, progress)));
        foreach (var light in lights)
        {
            field.DrawCircle(light, lightRadius, new Color(LightColor, 0.42f));
            field.DrawCircle(light, lightRadius * (1f - progress), new Color(LightColor, 0.22f));
            field.DrawArc(light, lightRadius, 0f, Mathf.Tau, 48, LightColor, 5f);
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Eclipse, [.. lights], lightRadius, delay, damage);

    private bool IsInDarkness(Player player)
    {
        return lights.All(light => player.GlobalPosition.DistanceTo(light) > lightRadius);
    }
}
