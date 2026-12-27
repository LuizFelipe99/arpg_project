using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat;

public partial class ImpactSprite : Sprite2D
{
    private const int FrameCount = 10;
    private const float FramesPerSecond = 22f;
    private const float FrameSize = 32f;
    private const float MinimumScale = 1.5f;
    private const float MaximumScale = 4f;
    private const float RadiusCoverage = 1.5f;

    private static readonly Dictionary<string, Texture2D> TexturesByStyle = [];

    private float _elapsedSeconds;

    public void Initialize(string style, Vector2 position, float radius, float opacity)
    {
        Texture = LoadTexture(style);
        Hframes = FrameCount;
        Position = position;
        var scale = Math.Clamp(radius * RadiusCoverage / FrameSize, MinimumScale, MaximumScale);
        Scale = Vector2.One * scale / ArtResolution.SpriteDensity;
        Modulate = new Color(1f, 1f, 1f, opacity);
    }

    public override void _Process(double delta)
    {
        _elapsedSeconds += (float)delta;
        var frame = (int)(_elapsedSeconds * FramesPerSecond);
        if (frame >= FrameCount)
        {
            QueueFree();
            return;
        }

        Frame = frame;
    }

    private static Texture2D LoadTexture(string style)
    {
        if (TexturesByStyle.TryGetValue(style, out var texture))
        {
            return texture;
        }

        texture = GD.Load<Texture2D>($"res://assets/effects/impact_{style}.png");
        TexturesByStyle[style] = texture;
        return texture;
    }
}
