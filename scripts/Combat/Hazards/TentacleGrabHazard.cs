using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class TentacleGrabHazard(Vector2 position, float radius, float delay, float damage, float holdSeconds) : IHazard
{
    private const string TexturePath = "res://assets/sprites/tide_tentacle.png";
    private const float TentacleSize = 150f;
    private const float EmergeSeconds = 0.14f;

    private static readonly Color BrineColor = new(0.06f, 0.24f, 0.34f);
    private static readonly Color SplashColor = new(0.7f, 0.95f, 1f);

    private readonly Texture2D _texture = TextureCache.Load(TexturePath);
    private float _elapsedSeconds;
    private bool _hasStruck;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (!_hasStruck && _elapsedSeconds >= delay)
        {
            _hasStruck = true;
            field.Effects.EmitBurst(position, SplashColor, 14, radius * 4f);
            field.StrikeAndParalyzePlayers(
                damage, holdSeconds, player => player.GlobalPosition.DistanceTo(position) <= radius);
        }

        return _elapsedSeconds >= delay + holdSeconds;
    }

    public void Draw(HazardField field)
    {
        if (!_hasStruck)
        {
            field.DrawCircle(position, radius, new Color(BrineColor, 0.5f));
            field.DrawCircle(position, radius * _elapsedSeconds / delay, new Color(HazardField.WarningColor, 0.28f));
            field.DrawArc(position, radius, 0f, Mathf.Tau, 36, new Color(HazardField.WarningColor, 0.95f), 3f);
            return;
        }

        var strikeSeconds = _elapsedSeconds - delay;
        var rise = Mathf.Min(1f, strikeSeconds / EmergeSeconds) * Mathf.Min(1f, (holdSeconds - strikeSeconds) / EmergeSeconds);
        field.DrawCircle(position, radius * 0.7f, new Color(BrineColor, 0.7f));
        var size = new Vector2(TentacleSize, TentacleSize * Mathf.Max(0.05f, rise));
        field.DrawTextureRect(_texture, new Rect2(position + new Vector2(-size.X / 2f, radius * 0.4f - size.Y), size), false);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.TentacleGrab, [position], radius, delay, damage, holdSeconds);
}
