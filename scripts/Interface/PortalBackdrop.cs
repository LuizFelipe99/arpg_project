using Godot;

namespace ArpgBase.Interface;

[Tool]
[GlobalClass]
public partial class PortalBackdrop : Control
{
    private const string TexturePath = "res://assets/brand/portal.jpg";
    private const float TextureCenter = 0.5f;
    private const float RingCenterHeight = 0.43f;
    private const float RingRadiusShare = 0.329f;

    [Export] public Texture2D Picture { get; set; } = GD.Load<Texture2D>(TexturePath);
    [Export] public float PortalPosition { get; set; } = 0.5f;
    [Export] public Color Tint { get; set; } = Colors.White;

    public Vector2 RingCenter => new(
        FindTextureLeft() + FindTextureSize().X * TextureCenter, FindTextureTop() + FindTextureSize().Y * RingCenterHeight);

    public float RingRadius => FindTextureSize().Y * RingRadiusShare;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        ClipContents = true;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        DrawTextureRect(Picture, new Rect2(FindTextureLeft(), FindTextureTop(), FindTextureSize()), false, Tint);
    }

    private Vector2 FindTextureSize()
    {
        var textureSize = Picture.GetSize();
        var scale = Mathf.Max(Size.Y / textureSize.Y, Size.X / textureSize.X);
        return textureSize * scale;
    }

    private float FindTextureLeft()
    {
        var width = FindTextureSize().X;
        return Mathf.Clamp(Size.X * PortalPosition - width * TextureCenter, Size.X - width, 0f);
    }

    private float FindTextureTop() => (Size.Y - FindTextureSize().Y) / 2f;
}
