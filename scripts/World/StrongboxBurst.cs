using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public partial class StrongboxBurst : Node2D
{
    private const int ShardCount = 18;
    private const int ReducedShardCount = 10;
    private const int SparkCount = 10;
    private const int PuffShardCount = 6;
    private const int ReducedPuffShardCount = 3;
    private const float Gravity = 900f;
    private const float BounceDamping = 0.35f;
    private const float GroundDrag = 6f;
    private const float LifetimeSeconds = 1.6f;
    private const float FadeSeconds = 0.5f;
    private const float DustSeconds = 0.7f;
    private const float DustMaximumRadius = 80f;
    private const float DustOpacity = 0.45f;
    private const float LaunchHeight = 64f;

    private static readonly Color[] ShardColors =
    [
        new(0.22f, 0.21f, 0.26f),
        new(0.32f, 0.31f, 0.37f),
        new(0.46f, 0.45f, 0.52f),
        new(0.44f, 0.37f, 0.28f),
        new(0.62f, 0.53f, 0.4f)
    ];

    private static readonly Color DustColor = new(0.55f, 0.5f, 0.46f);
    private static readonly Color OutlineColor = new(0.09f, 0.07f, 0.1f);

    private readonly List<Shard> _shards = [];
    private readonly RandomNumberGenerator _random = new();
    private float _elapsedSeconds;

    public void Burst(Color rarityColor)
    {
        AddShards(GameSettings.ReducesFlashes ? ReducedShardCount : ShardCount, 7f, 14f);
        if (GameSettings.ReducesFlashes)
        {
            return;
        }

        for (var sparkIndex = 0; sparkIndex < SparkCount; sparkIndex++)
        {
            _shards.Add(CreateShard(rarityColor, _random.RandfRange(4f, 6f)));
        }
    }

    public void Puff()
    {
        AddShards(GameSettings.ReducesFlashes ? ReducedPuffShardCount : PuffShardCount, 4f, 8f);
    }

    private void AddShards(int count, float minimumSize, float maximumSize)
    {
        for (var shardIndex = 0; shardIndex < count; shardIndex++)
        {
            _shards.Add(CreateShard(ShardColors[shardIndex % ShardColors.Length], _random.RandfRange(minimumSize, maximumSize)));
        }
    }

    public override void _Process(double delta)
    {
        var elapsed = (float)delta;
        _elapsedSeconds += elapsed;
        if (_elapsedSeconds >= LifetimeSeconds)
        {
            QueueFree();
            return;
        }

        for (var shardIndex = 0; shardIndex < _shards.Count; shardIndex++)
        {
            _shards[shardIndex] = Advance(_shards[shardIndex], elapsed);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawDust();
        var opacity = Mathf.Clamp((LifetimeSeconds - _elapsedSeconds) / FadeSeconds, 0f, 1f);
        foreach (var shard in _shards)
        {
            DrawShard(shard, opacity);
        }
    }

    private Shard CreateShard(Color color, float size)
    {
        var direction = Vector2.FromAngle(_random.RandfRange(0f, Mathf.Tau));
        var groundSpeed = _random.RandfRange(50f, 170f);
        return new Shard(
            Vector2.Zero,
            direction * new Vector2(groundSpeed, groundSpeed * 0.55f),
            LaunchHeight * _random.RandfRange(0.4f, 1f),
            _random.RandfRange(220f, 420f),
            _random.RandfRange(0f, Mathf.Tau),
            _random.RandfRange(-12f, 12f),
            size,
            color);
    }

    private static Shard Advance(Shard shard, float elapsed)
    {
        var verticalSpeed = shard.VerticalSpeed - Gravity * elapsed;
        var height = shard.Height + verticalSpeed * elapsed;
        var groundVelocity = shard.GroundVelocity;
        var spin = shard.Spin;
        if (height <= 0f)
        {
            height = 0f;
            verticalSpeed = Mathf.Abs(verticalSpeed) > 60f ? -verticalSpeed * BounceDamping : 0f;
            groundVelocity = groundVelocity.Lerp(Vector2.Zero, Mathf.Min(1f, GroundDrag * elapsed));
            spin *= 0.5f;
        }

        return shard with
        {
            GroundPosition = shard.GroundPosition + groundVelocity * elapsed,
            GroundVelocity = groundVelocity,
            Height = height,
            VerticalSpeed = verticalSpeed,
            Rotation = shard.Rotation + spin * elapsed,
            Spin = spin
        };
    }

    private void DrawDust()
    {
        if (_elapsedSeconds >= DustSeconds)
        {
            return;
        }

        var progress = _elapsedSeconds / DustSeconds;
        var radius = DustMaximumRadius * Mathf.Sqrt(progress);
        var alpha = DustOpacity * (1f - progress);
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, 0.5f));
        DrawCircle(Vector2.Zero, radius, new Color(DustColor, alpha * 0.5f));
        DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 32, new Color(DustColor, alpha), 4f);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawShard(Shard shard, float opacity)
    {
        var center = shard.GroundPosition + Vector2.Up * shard.Height;
        var halfSize = shard.Size / 2f;
        var corners = new[]
        {
            new Vector2(-halfSize, -halfSize * 0.6f),
            new Vector2(halfSize, -halfSize * 0.3f),
            new Vector2(halfSize * 0.7f, halfSize * 0.6f),
            new Vector2(-halfSize * 0.6f, halfSize * 0.5f)
        }.Select(corner => center + corner.Rotated(shard.Rotation)).ToArray();
        DrawPolyline([.. corners, corners[0]], new Color(OutlineColor, opacity), 2f);
        DrawColoredPolygon(corners, new Color(shard.Color, opacity));
    }

    private readonly record struct Shard(
        Vector2 GroundPosition,
        Vector2 GroundVelocity,
        float Height,
        float VerticalSpeed,
        float Rotation,
        float Spin,
        float Size,
        Color Color);
}
