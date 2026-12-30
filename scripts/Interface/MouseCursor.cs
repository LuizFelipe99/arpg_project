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

    private static readonly Dictionary<(string Path, int Size), Texture2D> Images = [];

    private static Window? _window;
    private static (string CursorId, int ImageSize) _shown;
    private static bool _isReplaced;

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
            var clickEffect = new ClickEffect();
            clickEffect.Pressed += ShowPressed;
            clickEffect.Released += ShowReleased;
            window.CallDeferred(Node.MethodName.AddChild, clickEffect);
        }

        Restore();
    }

    public static void Replace(Texture2D picture, Vector2 hotspot)
    {
        _isReplaced = true;
        Input.SetCustomMouseCursor(picture, Input.CursorShape.Arrow, hotspot);
    }

    public static void Restore()
    {
        _isReplaced = false;
        ShowReleased();
    }

    private static void ShowReleased() => Show(Worn.TexturePath, Worn.BrightTexturePath);

    private static void ShowPressed() => Show(Worn.PressedTexturePath, Worn.PressedTexturePath);

    private static void Show(string? restingPath, string? hoveringPath)
    {
        if (_window is null || _isReplaced)
        {
            return;
        }

        var imageSize = FindImageSize(_window);
        _shown = (Worn.Id, imageSize);
        Show(restingPath, Input.CursorShape.Arrow, imageSize);
        Show(hoveringPath, Input.CursorShape.PointingHand, imageSize);
    }

    private static void RefreshSize()
    {
        if (_shown == (Worn.Id, FindImageSize(_window!)))
        {
            return;
        }

        ShowReleased();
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

        Input.SetCustomMouseCursor(
            FindImage(texturePath, imageSize), shape, Vector2.One * Mathf.Round(imageSize * TipRatio));
    }

    private static Texture2D FindImage(string texturePath, int imageSize)
    {
        if (Images.TryGetValue((texturePath, imageSize), out var knownImage))
        {
            return knownImage;
        }

        var image = GD.Load<Texture2D>(texturePath).GetImage();
        image.Decompress();
        image.Resize(imageSize, imageSize, Image.Interpolation.Lanczos);
        return Images[(texturePath, imageSize)] = ImageTexture.CreateFromImage(image);
    }
}
