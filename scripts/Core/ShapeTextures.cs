using Godot;

namespace ArpgBase.Core;

public static class ShapeTextures
{
    private const int TextureSize = 128;
    private const float RingStrokeWidth = 7f;
    private const float Center = TextureSize / 2f;
    private const float OuterRadius = Center - 1f;

    public static Texture2D Disc { get; } = Paint(position => Cover(OuterRadius - position.DistanceTo(CenterPoint)));

    public static Texture2D Ring { get; } = Paint(position =>
    {
        var distance = position.DistanceTo(CenterPoint);
        return Cover(OuterRadius - distance) * Cover(distance - (OuterRadius - RingStrokeWidth));
    });

    public static Texture2D Diamond { get; } = Paint(position =>
    {
        var offset = (position - CenterPoint).Abs();
        return Cover(OuterRadius - (offset.X + offset.Y));
    });

    public static Texture2D Glow { get; } = Paint(position =>
    {
        var closeness = Cover(1f - position.DistanceTo(CenterPoint) / OuterRadius);
        return closeness * closeness;
    });

    private static Vector2 CenterPoint => new(Center, Center);

    private static float Cover(float distanceInside)
    {
        return Mathf.Clamp(distanceInside, 0f, 1f);
    }

    private static Texture2D Paint(Func<Vector2, float> calculateCoverage)
    {
        var image = Image.CreateEmpty(TextureSize, TextureSize, false, Image.Format.Rgba8);
        for (var y = 0; y < TextureSize; y++)
        {
            for (var x = 0; x < TextureSize; x++)
            {
                image.SetPixel(x, y, new Color(1f, 1f, 1f, calculateCoverage(new Vector2(x + 0.5f, y + 0.5f))));
            }
        }

        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
