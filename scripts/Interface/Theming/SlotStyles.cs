using Godot;

namespace ArpgBase.Interface.Theming;

public static class SlotStyles
{
    private const float Corner = 24f;

    private static readonly Color HighlightedFrame = new(1.5f, 1.4f, 1.3f);
    private static readonly Dictionary<(Color Tint, bool IsHighlighted), CryptStyleBox> KnownStyles = [];

    public static CryptStyleBox Find(Color tint, bool isHighlighted)
    {
        if (KnownStyles.TryGetValue((tint, isHighlighted), out var knownStyle))
        {
            return knownStyle;
        }

        return KnownStyles[(tint, isHighlighted)] = Create(tint, isHighlighted);
    }

    private static CryptStyleBox Create(Color tint, bool isHighlighted)
    {
        return new CryptStyleBox
        {
            Frame = CryptStyles.Load("slot"),
            Glow = CryptStyles.Load("slot_glow"),
            Corner = Vector2.One * Corner,
            FrameColor = isHighlighted ? HighlightedFrame : Colors.White,
            GlowColor = isHighlighted ? tint.Lightened(0.35f) : tint
        };
    }
}
