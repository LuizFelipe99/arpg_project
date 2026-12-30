using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public static class InterfaceScale
{
    public const float Compact = 0.8f;
    public const float Medium = 0.9f;
    public const float Large = 1f;
    public const float LargestWindowScale = 1.3f;

    private static readonly Vector2 MinimumArea = new(1280f, 720f);

    private static Window? _window;

    public static event Action? Changed;

    public static float Factor => _window?.ContentScaleFactor ?? 1f;

    public static void Attach(Window window)
    {
        if (_window != window)
        {
            _window = window;
            window.SizeChanged += Apply;
        }

        Apply();
    }

    public static void Apply()
    {
        if (_window is null)
        {
            return;
        }

        var factor = ChooseFactor(_window.Size, GameSettings.InterfaceSize);
        InterfaceFonts.Sharpen(FindStretch(_window.Size) * factor * LargestWindowScale);
        if (Mathf.IsEqualApprox(factor, _window.ContentScaleFactor))
        {
            return;
        }

        _window.ContentScaleFactor = factor;
        Changed?.Invoke();
    }

    private static float FindStretch(Vector2 windowSize)
    {
        return Mathf.Min(windowSize.X / MinimumArea.X, windowSize.Y / MinimumArea.Y);
    }

    private static float ChooseFactor(Vector2 windowSize, float chosenSize)
    {
        if (MobilePlatform.IsActive)
        {
            return Large;
        }

        var stretch = FindStretch(windowSize);
        return stretch <= 1f ? 1f : Mathf.Clamp(chosenSize, 1f / stretch, 1f);
    }
}
