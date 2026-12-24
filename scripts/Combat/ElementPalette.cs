using Godot;

namespace ArpgBase.Combat;

public sealed record ElementColors(string EdgeColorHex, string ColorHex, string CoreColorHex);

public readonly record struct ElementPalette(Color Edge, Color Main, Color Core)
{
    private const float TintStrength = 0.6f;
    private const float TintBrightness = 1.5f;

    public static readonly ElementPalette Ember = new(
        new Color(0.78f, 0.22f, 0.05f), new Color(1f, 0.52f, 0.14f), new Color(1f, 0.88f, 0.5f));

    public Color BodyTint => new(Colors.White.Lerp(Main * TintBrightness, TintStrength), 1f);

    public static ElementPalette FromColor(Color color)
    {
        return new ElementPalette(color, color.Lightened(0.4f), color.Lightened(0.6f));
    }

    public static ElementPalette Create(ElementColors colors)
    {
        return new ElementPalette(
            Color.FromHtml(colors.EdgeColorHex),
            Color.FromHtml(colors.ColorHex),
            Color.FromHtml(colors.CoreColorHex));
    }
}
