using ArpgBase.Core;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public static class MouseCursor
{
    private const float ImageSize = 42f;
    private const float SmallestImageSize = 32f;
    private const float LargestImageSize = 128f;
    private const float TipRatio = 0.085f;

    private static Window? _window;
    private static (string CursorId, int ImageSize) _shown;

    public static IReadOnlyList<CursorDefinition> Options { get; private set; } = [];

    public static CursorDefinition Worn =>
        Options.FirstOrDefault(cursor => cursor.Id == GameSettings.CursorId) ?? Options[0];

    public static void Attach(Window window)
    {
        if (MobilePlatform.IsActive)
        {
            return;
        }

        Options = GameCatalog.LoadTable<CursorDefinition>("cursors");
        if (_window != window)
        {
            _window = window;
            window.SizeChanged += RefreshSize;
        }

        Restore();
    }

    public static void Restore()
    {
        if (_window is null)
        {
            return;
        }

        var cursor = Worn;
        var imageSize = FindImageSize(_window);
        _shown = (cursor.Id, imageSize);
        Show(cursor.TexturePath, Input.CursorShape.Arrow, imageSize);
        Show(cursor.BrightTexturePath, Input.CursorShape.PointingHand, imageSize);
    }

    private static void RefreshSize()
    {
        if (_shown == (Worn.Id, FindImageSize(_window!)))
        {
            return;
        }

        Restore();
    }

    private static int FindImageSize(Window window)
    {
        var size = ImageSize * InterfaceScale.FindStretch(window.Size);
        return Mathf.RoundToInt(Mathf.Clamp(size, SmallestImageSize, LargestImageSize));
    }

    private static void Show(string? texturePath, Input.CursorShape shape, int imageSize)
    {
        if (texturePath is null)
        {
            Input.SetCustomMouseCursor(null, shape);
            return;
        }

        var image = GD.Load<Texture2D>(texturePath).GetImage();
        image.Decompress();
        image.Resize(imageSize, imageSize, Image.Interpolation.Lanczos);
        Input.SetCustomMouseCursor(
            ImageTexture.CreateFromImage(image), shape, Vector2.One * Mathf.Round(imageSize * TipRatio));
    }
}
