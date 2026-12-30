using Godot;

namespace ArpgBase.Interface.Theming;

public static class InterfaceFonts
{
    public static readonly FontFile Text = GD.Load<FontFile>("res://assets/fonts/Philosopher-Bold.woff2");

    private static readonly FontFile Title = GD.Load<FontFile>("res://assets/fonts/Cinzel-Bold.woff2");

    public static void Sharpen(float pixelsPerPoint)
    {
        Text.Oversampling = pixelsPerPoint;
        Title.Oversampling = pixelsPerPoint;
    }
}
