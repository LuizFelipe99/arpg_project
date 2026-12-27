namespace ArpgBase.Players.Motions;

public sealed record HeroGripRules(
    IReadOnlyList<HeroHold> Holds,
    IReadOnlyList<HeroBowStance> BowStances,
    IReadOnlyList<HeroGrip> Grips)
{
    private const string EmptyHoldId = "Empty";

    private readonly Dictionary<string, HeroHold> _holdsById = Holds.ToDictionary(hold => hold.Id);
    private readonly Dictionary<string, HeroGrip> _gripsByWeapon = Grips.ToDictionary(grip => grip.Weapon);

    public HeroGrip? FindGrip(string iconPath)
    {
        return _gripsByWeapon.GetValueOrDefault(Path.GetFileNameWithoutExtension(iconPath));
    }

    public HeroBowStance? FindBowStance(HeroView view)
    {
        return BowStances.FirstOrDefault(stance => stance.View == view.Index);
    }

    public HeroHold GetHold(HeroGrip? grip) => _holdsById[grip?.HoldId ?? EmptyHoldId];
}
