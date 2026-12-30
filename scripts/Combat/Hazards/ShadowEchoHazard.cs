using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class ShadowEchoHazard(IReadOnlyList<Vector2> lanterns, int echoCount, float lifetime, float damage) : IHazard
{
    public const float FirstDelay = 1.5f;

    private const float SecondsBetweenEchoes = 1f;
    private const float TouchRadius = 34f;
    private const float SecondsBetweenTouches = 0.8f;
    private const float HaloRadius = 40f;
    private const int PathDotCount = 7;

    private static readonly Color ShadowColor = new(0.1f, 0.03f, 0.16f);
    private static readonly Color GlowColor = new(0.92f, 0.68f, 1f);

    private readonly ShadowLanterns _lanterns = new(lanterns);
    private readonly EchoTrail _trail = new(FindDelay(echoCount));
    private readonly HashSet<int> _burnedEchoes = [];
    private Player? _owner;
    private float _elapsedSeconds;
    private float _touchCooldown;

    public static float FindDelay(int echoIndex) => FirstDelay + SecondsBetweenEchoes * echoIndex;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        _touchCooldown -= elapsedSeconds;
        _owner = field.LocalPlayer;
        _trail.Record(_owner.GlobalPosition, elapsedSeconds);
        for (var echoIndex = 0; echoIndex < echoCount; echoIndex++)
        {
            AdvanceEcho(field, echoIndex);
        }

        var isOver = _elapsedSeconds > FirstDelay && field.IsBossVulnerable;
        return isOver || _elapsedSeconds >= lifetime || !field.HasLivingBoss;
    }

    public void Draw(HazardField field)
    {
        _lanterns.Draw(field, _elapsedSeconds);
        if (_owner is not { IsAlive: true } owner)
        {
            return;
        }

        for (var echoIndex = 0; echoIndex < echoCount; echoIndex++)
        {
            if (FindEcho(echoIndex) is { } position)
            {
                DrawPath(field, echoIndex);
                DrawEcho(field, owner.BodySprite, position);
            }
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.ShadowEcho, [.. lanterns], echoCount, lifetime, damage);

    private Vector2? FindEcho(int echoIndex)
    {
        return _burnedEchoes.Contains(echoIndex) ? null : _trail.FindPosition(FindDelay(echoIndex));
    }

    private void AdvanceEcho(HazardField field, int echoIndex)
    {
        if (FindEcho(echoIndex) is not { } position)
        {
            return;
        }

        if (_lanterns.IsBurning(position, _elapsedSeconds))
        {
            _burnedEchoes.Add(echoIndex);
            field.Effects.EmitBurst(position, GlowColor, 28, 280f);
            return;
        }

        if (_touchCooldown <= 0f && field.HitPlayersWithin(position, TouchRadius, damage, 0f))
        {
            _touchCooldown = SecondsBetweenTouches;
        }
    }

    private void DrawPath(HazardField field, int echoIndex)
    {
        var delay = FindDelay(echoIndex);
        for (var dotIndex = 1; dotIndex < PathDotCount; dotIndex++)
        {
            if (_trail.FindPosition(delay * (1f - dotIndex / (float)PathDotCount)) is { } dot)
            {
                field.DrawCircle(dot, 6f, new Color(GlowColor, 0.85f));
            }
        }
    }

    private static void DrawEcho(HazardField field, Sprite2D body, Vector2 position)
    {
        field.DrawCircle(position, TouchRadius, new Color(GlowColor, 0.4f));
        field.DrawArc(position, TouchRadius, 0f, Mathf.Tau, 32, new Color(GlowColor, 0.85f), 2.5f);
        var frameSize = body.Texture.GetSize() / new Vector2(body.Hframes, body.Vframes);
        var source = new Rect2(frameSize * body.FrameCoords, frameSize);
        var scale = body.GlobalScale.Abs();
        var bodyRect = body.GetRect();
        var offset = body.GlobalPosition - body.GetParent<Node2D>().GlobalPosition;
        var target = new Rect2(position + offset + bodyRect.Position * scale, bodyRect.Size * scale);
        field.DrawCircle(target.GetCenter(), HaloRadius, new Color(GlowColor, 0.45f));
        field.DrawTextureRectRegion(body.Texture, target, source, ShadowColor);
    }
}
