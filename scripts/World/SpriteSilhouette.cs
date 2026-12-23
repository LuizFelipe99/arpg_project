using Godot;

namespace ArpgBase.World;

public sealed class SpriteSilhouette
{
    private const int SolidAlpha = 153;
    private const int BytesPerPixel = 4;
    private const int AlphaOffset = 3;

    private static readonly Dictionary<Texture2D, SpriteSilhouette> SilhouettesByTexture = [];

    private readonly bool[,] _solidPixels;

    private SpriteSilhouette(Texture2D texture, Vector2I frameCounts)
    {
        var image = texture.GetImage();
        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.Convert(Image.Format.Rgba8);
        var pixels = image.GetData();
        var frameHeight = image.GetHeight() / frameCounts.Y;
        Width = image.GetWidth() / frameCounts.X;
        _solidPixels = new bool[Width, frameHeight];
        for (var row = 0; row < frameHeight; row++)
        {
            for (var column = 0; column < Width; column++)
            {
                var alpha = pixels[(row * image.GetWidth() + column) * BytesPerPixel + AlphaOffset];
                MarkPixel(column, row, alpha >= SolidAlpha);
            }
        }

        BottomPadding = frameHeight - Height;
    }

    public int Width { get; }
    public int Height { get; private set; }
    public int BottomPadding { get; }

    public static SpriteSilhouette Of(Texture2D texture, Vector2I frameCounts)
    {
        if (SilhouettesByTexture.TryGetValue(texture, out var knownSilhouette))
        {
            return knownSilhouette;
        }

        var silhouette = new SpriteSilhouette(texture, frameCounts);
        SilhouettesByTexture[texture] = silhouette;
        return silhouette;
    }

    public bool IsSolid(int column, int heightAboveFoot)
    {
        var row = Height - 1 - heightAboveFoot;
        return column >= 0 && column < Width && row >= 0 && row < Height && _solidPixels[column, row];
    }

    private void MarkPixel(int column, int row, bool isSolid)
    {
        if (!isSolid)
        {
            return;
        }

        _solidPixels[column, row] = true;
        Height = row + 1;
    }
}
