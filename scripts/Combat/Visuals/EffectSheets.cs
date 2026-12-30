namespace ArpgBase.Combat.Visuals;

public static class EffectSheets
{
    public static readonly EffectSheet Flame = CreateColored("flame", 14);
    public static readonly EffectSheet Fireball = CreateColored("fireball", 12);
    public static readonly EffectSheet Breath = CreateColored("breath", 16);
    public static readonly EffectSheet Crystals = CreateColored("crystals", 4);
    public static readonly EffectSheet IceLance = CreateColored("ice_lance", 8);
    public static readonly EffectSheet FrostGround = CreateColored("frost_ground", 1);
    public static readonly EffectSheet Shards = CreateColored("shards", 12);
    public static readonly EffectSheet Arcs = CreateColored("arcs", 8);
    public static readonly EffectSheet ElectricBurst = CreateColored("electric_burst", 12);
    public static readonly EffectSheet Mist = CreateColored("mist", 12);
    public static readonly EffectSheet Soul = CreateColored("soul", 12);
    public static readonly EffectSheet Plasma = CreateColored("plasma", 12);
    public static readonly EffectSheet GhostBurst = CreateColored("ghost_burst", 14);
    public static readonly EffectSheet Venom = CreateColored("venom", 12);
    public static readonly EffectSheet Splash = CreateColored("splash", 14);
    public static readonly EffectSheet Sparks = CreateColored("sparks", 10);
    public static readonly EffectSheet Hit = CreateColored("hit", 9);
    public static readonly EffectSheet Puff = new("puff", 4, EffectLayer.Edge, EffectLayer.Main);
    public static readonly EffectSheet Explosion = new(
        "explosion", 16, EffectLayer.Shade, EffectLayer.Edge, EffectLayer.Main, EffectLayer.Core);
    public static readonly EffectSheet Void = new(
        "void", 12, EffectLayer.Edge, EffectLayer.Main, EffectLayer.Core, EffectLayer.Shade);
    public static readonly EffectSheet Glow = new("glow", 1, EffectLayer.Main);
    public static readonly EffectSheet Ring = new("ring", 1, EffectLayer.Main);
    public static readonly EffectSheet Streak = new("streak", 1, EffectLayer.Main);
    public static readonly EffectSheet Blade = new("blade", 1, EffectLayer.Main);

    private static readonly EffectSheet[] All =
    [
        Flame, Fireball, Breath, Crystals, IceLance, FrostGround, Shards, Arcs, ElectricBurst, Mist, Soul, Plasma,
        GhostBurst, Venom, Splash, Sparks, Hit, Puff, Explosion, Void, Glow, Ring, Streak, Blade
    ];

    public static int Preload() => All.Count(sheet => sheet.Texture is not null);

    private static EffectSheet CreateColored(string name, int frameCount)
    {
        return new EffectSheet(name, frameCount, EffectLayer.Edge, EffectLayer.Main, EffectLayer.Core);
    }
}
