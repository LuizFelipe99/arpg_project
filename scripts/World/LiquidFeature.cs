namespace ArpgBase.World;

public sealed record LiquidFeature(
    IReadOnlyList<string> Colors,
    string GlowColor,
    int LakeCount,
    int RiverCount,
    int RiverWidth);
