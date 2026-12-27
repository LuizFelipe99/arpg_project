using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public partial class Waypoint : Interactable
{
    private const float PixelScale = 3f;
    private const string DormantTexturePath = "res://assets/sprites/waypoint_dormant.png";
    private const string ActiveTexturePath = "res://assets/sprites/waypoint_active.png";

    private static readonly Vector2 PlatformCenter = new(17f, 9.5f);
    private static readonly Color ActiveColor = new(0.35f, 0.8f, 1f);

    private readonly Texture2D _dormantTexture = GD.Load<Texture2D>(DormantTexturePath);
    private readonly Texture2D _activeTexture = GD.Load<Texture2D>(ActiveTexturePath);

    private bool _isActive;

    public void SetActive(bool isActive)
    {
        _isActive = isActive;
        GetNode<PointLight2D>("Light").Enabled = isActive;
    }

    public override void _Draw()
    {
        DrawSetTransform(-PlatformCenter * PixelScale, 0f, Vector2.One * PixelScale / ArtResolution.SpriteDensity);
        DrawTexture(_isActive ? _activeTexture : _dormantTexture, Vector2.Zero);
        if (!_isActive)
        {
            return;
        }

        DrawSetTransform(Vector2.Zero);
        var pulse = 0.28f + 0.08f * Mathf.Sin(ElapsedSeconds * 3f);
        var baseColor = new Color(ActiveColor, pulse);
        var topColor = new Color(ActiveColor, 0f);
        DrawPolygon(
            [new Vector2(-24f, 4f), new Vector2(24f, 4f), new Vector2(32f, -90f), new Vector2(-32f, -90f)],
            [baseColor, baseColor, topColor, topColor]);
    }
}
