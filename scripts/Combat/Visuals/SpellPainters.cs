using ArpgBase.Skills;

namespace ArpgBase.Combat.Visuals;

public static class SpellPainters
{
    private static readonly IEffectPainter Whirlwind = new WhirlwindPainter();
    private static readonly IEffectPainter BladeRing = new OrbitPainter(
        new OrbitStyle(6, 1.05f, false, 0.5f, 0f) { PaintPiece = ShapePainter.PaintDagger });
    private static readonly IEffectPainter ShieldRing = new OrbitPainter(
        new OrbitStyle(6, 1.15f, true, 0f, 0.9f) { PaintPiece = ShapePainter.PaintShield });
    private static readonly IEffectPainter FlameRing = new FlamePainter(true);
    private static readonly IEffectPainter Flames = new FlamePainter(false);
    private static readonly IEffectPainter Cloud = new CloudPainter();
    private static readonly IEffectPainter Stakes = new StakesPainter();
    private static readonly IEffectPainter DuelCircle = new DuelCirclePainter();
    private static readonly IEffectPainter BurningCracks = new CrackPainter(true);
    private static readonly IEffectPainter Cracks = new CrackPainter(false);
    private static readonly IEffectPainter Sun = new SunPainter();
    private static readonly IEffectPainter StormOrb = new StormOrbPainter();
    private static readonly IEffectPainter VoidOrb = new VoidOrbPainter();
    private static readonly IEffectPainter ToxinOrb = new ToxinOrbPainter();
    private static readonly IEffectPainter Totem = new TotemPainter();
    private static readonly IEffectPainter BladeVortex = new BladeVortexPainter();
    private static readonly IEffectPainter Roar = new PulsePainter(3, false);
    private static readonly IEffectPainter Shock = new PulsePainter(2, false);
    private static readonly IEffectPainter Gather = new PulsePainter(2, true);
    private static readonly IEffectPainter Frost = new FrostPainter();
    private static readonly IEffectPainter CurseWave = new CurseWavePainter();
    private static readonly IEffectPainter Rot = new RotPainter();
    private static readonly IEffectPainter SpinCut = new SpinCutPainter();
    private static readonly IEffectPainter LandingCuts = new CutsPainter(3);
    private static readonly IEffectPainter Dust = new DustPainter();
    private static readonly IEffectPainter Blast = new BurstPainter(EffectSheets.Explosion);
    private static readonly IEffectPainter FieryBlast = new BurstPainter(EffectSheets.Explosion, ElementPalette.Ember);
    private static readonly IEffectPainter IceBlast = new BurstPainter(EffectSheets.Shards);
    private static readonly IEffectPainter StormBlast = new BurstPainter(EffectSheets.ElectricBurst);
    private static readonly IEffectPainter SoulBlast = new BurstPainter(EffectSheets.GhostBurst);
    private static readonly IEffectPainter VenomBlast = new BurstPainter(EffectSheets.Splash);
    private static readonly IEffectPainter Breath = new BreathPainter();
    private static readonly IEffectPainter Sweep = new SweepPainter();
    private static readonly IEffectPainter Stab = new StabPainter();
    private static readonly IEffectPainter ShieldPush = new ShieldPushPainter();
    private static readonly IEffectPainter HammerFall = new HammerFallPainter();
    private static readonly IEffectPainter TargetCuts = new CutsPainter(2);
    private static readonly IEffectPainter OrbMissile = new OrbMissilePainter();
    private static readonly IEffectPainter FireMissile = new CometPainter(EffectSheets.Fireball, 9f);
    private static readonly IEffectPainter IceMissile = new IceMissilePainter();
    private static readonly IEffectPainter SoulMissile = new CometPainter(EffectSheets.Soul, 9f);
    private static readonly IEffectPainter VenomMissile = new CometPainter(EffectSheets.Venom, 8f);
    private static readonly IEffectPainter ShieldMissile = new ShieldMissilePainter();
    private static readonly IEffectPainter BladeMissile = new BladeMissilePainter();
    private static readonly IEffectPainter AxeMissile = new AxeMissilePainter();
    private static readonly IEffectPainter SteelArrow = new ArrowMissilePainter(false);
    private static readonly IEffectPainter InfusedArrow = new ArrowMissilePainter(true);
    private static readonly IEffectPainter SteelArrowFlight = new FlightPainter(SteelArrow, 7f);
    private static readonly IEffectPainter InfusedArrowFlight = new FlightPainter(InfusedArrow, 7f);
    private static readonly IEffectPainter BladeFlight = new FlightPainter(BladeMissile, 6f);
    private static readonly IEffectPainter VenomFlight = new FlightPainter(VenomMissile, 6f);
    private static readonly IEffectPainter SoulFlight = new FlightPainter(SoulMissile, 6f);

    public static IEffectPainter Dusty => Dust;

    public static IEffectPainter Summoning => Rot;

    public static IEffectPainter Hammer => HammerFall;

    public static IEffectPainter Cuts => TargetCuts;

    public static IEffectPainter Thrust => Stab;

    public static IEffectPainter ForArea(SkillKind kind, SkillVisual visual, Element element)
    {
        return kind switch
        {
            SkillKind.Aura => ForAura(visual),
            SkillKind.Orb => ForOrb(visual, element),
            _ => ForGround(visual, element)
        };
    }

    public static IEffectPainter ForWave(SkillDefinition skill)
    {
        if (skill.Kind == SkillKind.Shout)
        {
            return skill.ResourceOnCast > 0f ? Roar : Gather;
        }

        var isLeap = skill.Kind == SkillKind.Leap;
        return (skill.Visual, skill.Element) switch
        {
            (_, Element.Ice) => Frost,
            (_, Element.Fire) => Blast,
            (_, Element.Poison) => Rot,
            (_, Element.Death) => CurseWave,
            (_, Element.Lightning) => StormBlast,
            (SkillVisual.Axe, _) => Cracks,
            (SkillVisual.Blade, _) => isLeap ? LandingCuts : SpinCut,
            (SkillVisual.Default, _) when isLeap => Dust,
            _ => Shock
        };
    }

    public static IEffectPainter? ForCone(SkillDefinition skill)
    {
        return (skill.Visual, skill.Element) switch
        {
            (SkillVisual.Axe, Element.Physical) => null,
            (SkillVisual.Blade, _) => Stab,
            (SkillVisual.Shield, _) => ShieldPush,
            (_, Element.Death) => Sweep,
            (_, Element.Physical) => null,
            _ => Breath
        };
    }

    public static IEffectPainter ForBlast(Element element)
    {
        return element switch
        {
            Element.Physical => FieryBlast,
            Element.Ice => IceBlast,
            Element.Lightning => StormBlast,
            Element.Death => SoulBlast,
            Element.Poison => VenomBlast,
            _ => Blast
        };
    }

    public static IEffectPainter ForArrow(bool isInfused) => isInfused ? InfusedArrow : SteelArrow;

    public static IEffectPainter ForMissile(SkillVisual visual, Element element)
    {
        return (visual, element) switch
        {
            (SkillVisual.Arrow, _) => ForArrow(element != Element.Physical),
            (SkillVisual.Axe, _) => AxeMissile,
            (SkillVisual.Blade, _) => BladeMissile,
            (SkillVisual.Shield, _) => ShieldMissile,
            (SkillVisual.Soul, _) => SoulMissile,
            (SkillVisual.Venom, _) => VenomMissile,
            (_, Element.Fire) => FireMissile,
            (_, Element.Ice) => IceMissile,
            (_, Element.Death) => SoulMissile,
            (_, Element.Poison) => VenomMissile,
            _ => OrbMissile
        };
    }

    public static IEffectPainter? ForLink(SkillVisual visual, Element element)
    {
        return (visual, element) switch
        {
            (SkillVisual.Arrow, Element.Physical) => SteelArrowFlight,
            (SkillVisual.Arrow, _) => InfusedArrowFlight,
            (SkillVisual.Blade, _) => BladeFlight,
            (SkillVisual.Venom, _) => VenomFlight,
            (SkillVisual.Soul, _) => SoulFlight,
            _ => null
        };
    }

    private static IEffectPainter ForAura(SkillVisual visual)
    {
        return visual switch
        {
            SkillVisual.Axe => Whirlwind,
            SkillVisual.Blade => BladeRing,
            SkillVisual.Shield => ShieldRing,
            _ => FlameRing
        };
    }

    private static IEffectPainter ForOrb(SkillVisual visual, Element element)
    {
        return element switch
        {
            Element.Fire => Sun,
            Element.Death => VoidOrb,
            Element.Poison => ToxinOrb,
            Element.Physical => visual == SkillVisual.Blade ? BladeVortex : Totem,
            _ => StormOrb
        };
    }

    private static IEffectPainter ForGround(SkillVisual visual, Element element)
    {
        if (element == Element.Poison)
        {
            return Cloud;
        }

        if (element != Element.Physical)
        {
            return Flames;
        }

        return visual switch
        {
            SkillVisual.Axe => BurningCracks,
            SkillVisual.Blade => DuelCircle,
            _ => Stakes
        };
    }
}
