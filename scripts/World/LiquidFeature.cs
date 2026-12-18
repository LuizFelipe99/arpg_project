namespace ArpgBase.World;

public sealed record LiquidFeature(
    string TexturePath,
    string GlowColor,
    int LakeCount,
    int RiverCount,
    int RiverWidth);
