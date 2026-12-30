using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class ShadowLanterns(IReadOnlyList<Vector2> positions)
{
    private const string TexturePath = "res://assets/sprites/shadow_lantern.png";
    private const float SpriteSize = 84f;
    private const float LightRadius = 95f;
    private const float IgnitionSeconds = 3f;
    private const float LitSeconds = 2.6f;
    private const float WarningSeconds = 0.8f;

    private static readonly Color LightColor = new(1f, 0.88f, 0.55f);
    private static readonly Color UnlitShade = new(0.45f, 0.4f, 0.55f);

    private readonly Texture2D _texture = TextureCache.Load(TexturePath);

    public IReadOnlyList<Vector2> Positions => positions;

    public bool IsBurning(Vector2 shadow, float seconds)
    {
        return seconds >= IgnitionSeconds && positions[FindTurnIndex(seconds)].DistanceTo(shadow) <= LightRadius;
    }

    public void Draw(HazardField field, float seconds)
    {
        var turnIndex = FindTurnIndex(seconds);
        var isIgnited = seconds >= IgnitionSeconds;
        var litIndex = isIgnited ? turnIndex : -1;
        var nextIndex = isIgnited ? (turnIndex + 1) % positions.Count : 0;
        var secondsUntilNext = isIgnited
            ? LitSeconds - (seconds - IgnitionSeconds) % LitSeconds
            : IgnitionSeconds - seconds;
        var nextProgress = Mathf.Clamp(1f - secondsUntilNext / WarningSeconds, 0f, 1f);
        for (var index = 0; index < positions.Count; index++)
        {
            DrawLantern(field, positions[index], index == litIndex, index == nextIndex ? nextProgress : 0f);
        }
    }

    private int FindTurnIndex(float seconds)
    {
        return (int)(Mathf.Max(0f, seconds - IgnitionSeconds) / LitSeconds) % positions.Count;
    }

    private void DrawLantern(HazardField field, Vector2 position, bool isLit, float nextProgress)
    {
        if (isLit)
        {
            field.DrawCircle(position, LightRadius, new Color(LightColor, 0.3f));
            field.DrawCircle(position, LightRadius * 0.6f, new Color(LightColor, 0.25f));
        }
        else if (nextProgress > 0f)
        {
            field.DrawCircle(position, LightRadius * nextProgress, new Color(LightColor, 0.14f));
        }

        field.DrawArc(position, LightRadius, 0f, Mathf.Tau, 48, new Color(LightColor, isLit ? 0.95f : 0.35f), isLit ? 4f : 2f);
        var corner = position - new Vector2(SpriteSize / 2f, SpriteSize * 0.7f);
        field.DrawTextureRect(
            _texture, new Rect2(corner, SpriteSize, SpriteSize), false, isLit ? LightColor.Lightened(0.4f) : UnlitShade);
    }
}
