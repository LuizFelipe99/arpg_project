using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public sealed class HeldCurrency
{
    private const int CursorSize = 40;
    private static readonly Vector2 CursorHotspot = new(4f, 4f);

    private readonly Dictionary<string, Texture2D> _cursorsByCurrency = [];
    private CurrencySlotButton? _sourceButton;

    public event Action? Changed;

    public CurrencyDisplay? Currency => _sourceButton?.Currency;
    public bool IsHolding => _sourceButton is not null;

    public void Hold(CurrencySlotButton sourceButton)
    {
        _sourceButton?.DisplayHeld(false);
        _sourceButton = sourceButton;
        sourceButton.DisplayHeld(true);
        Input.SetCustomMouseCursor(FindCursor(sourceButton), Input.CursorShape.Arrow, CursorHotspot);
        Changed?.Invoke();
    }

    public void Release()
    {
        if (_sourceButton is null)
        {
            return;
        }

        _sourceButton.DisplayHeld(false);
        _sourceButton = null;
        Input.SetCustomMouseCursor(null);
        Changed?.Invoke();
    }

    private Texture2D FindCursor(CurrencySlotButton sourceButton)
    {
        var currencyId = sourceButton.Currency.Id;
        if (_cursorsByCurrency.TryGetValue(currencyId, out var cursor))
        {
            return cursor;
        }

        var image = sourceButton.CurrencyIcon.GetImage();
        image.Decompress();
        image.Resize(CursorSize, CursorSize, Image.Interpolation.Bilinear);
        cursor = ImageTexture.CreateFromImage(image);
        _cursorsByCurrency[currencyId] = cursor;
        return cursor;
    }
}
