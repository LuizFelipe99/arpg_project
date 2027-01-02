using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class VoidCloneHazard(IReadOnlyList<Vector2> positions, float delay, float blastRadius, float damage, float scale)
    : IHazard
{
    private const string CloneTexturePath = "res://assets/sprites/vexara.png";
    private const float CloneDensity = 7.4f;
    private const float BodyLiftRatio = 0.96f;
    private const float FlickerSpeed = 9f;

    private static Texture2D? _cloneTexture;

    private float _elapsedSeconds;

    private static Texture2D CloneTexture => _cloneTexture ??= GD.Load<Texture2D>(CloneTexturePath);

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        foreach (var position in positions)
        {
            field.Effects.EmitBurst(position, VoidPoolHazard.VoidColor.Lightened(0.3f), 18, blastRadius * 3f);
        }

        field.HitPlayers(damage, 0f, player => positions.Any(position => player.GlobalPosition.DistanceTo(position) <= blastRadius));
        return true;
    }

    public void Draw(HazardField field)
    {
        var progress = Mathf.Clamp(_elapsedSeconds / delay, 0f, 1f);
        var texture = CloneTexture;
        var size = texture.GetSize() * scale / CloneDensity;
        var flicker = 0.78f + 0.12f * Mathf.Sin(_elapsedSeconds * FlickerSpeed);
        foreach (var position in positions)
        {
            field.DrawCircle(position, blastRadius, new Color(VoidPoolHazard.VoidColor, 0.08f + 0.14f * progress));
            field.DrawArc(position, blastRadius, 0f, Mathf.Tau, 40, new Color(VoidPoolHazard.VoidColor, 0.5f + 0.4f * progress), 2.5f);
            var spriteOrigin = position - new Vector2(size.X / 2f, size.Y * BodyLiftRatio);
            field.DrawTextureRect(texture, new Rect2(spriteOrigin, size), false, new Color(1f, 1f, 1f, flicker));
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.VoidClone, [.. positions], delay, blastRadius, damage, scale);
}
