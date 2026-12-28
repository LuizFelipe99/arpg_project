using ArpgBase.Core;
using ArpgBase.Mobile;
using Godot;

namespace ArpgBase.Interface;

public static class InterfaceScale
{
    public const float Compact = 0.8f;
    public const float Medium = 0.9f;
    public const float Large = 1f;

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
        if (Mathf.IsEqualApprox(factor, _window.ContentScaleFactor))
        {
            return;
        }

        _window.ContentScaleFactor = factor;
        Changed?.Invoke();
    }

    private static float ChooseFactor(Vector2 windowSize, float chosenSize)
    {
        if (MobilePlatform.IsActive)
        {
            return Large;
        }

        var stretch = Mathf.Min(windowSize.X / MinimumArea.X, windowSize.Y / MinimumArea.Y);
        return stretch <= 1f ? 1f : Mathf.Clamp(chosenSize, 1f / stretch, 1f);
    }
}
