using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Skills;

namespace ArpgBase.Players.Powers;

public sealed class ItemPowers(GameCatalog catalog)
{
    private readonly Dictionary<ItemPowerKind, ItemPower> _powers = [];

    public IEnumerable<ItemPower> Charged => _powers.Values.Where(power => power.Charge > 0f);

    public float LifeCostFraction => _powers.Values.Sum(power => power.LifeCostFraction);

    public void Equip(IEnumerable<UniquePower> equippedPowers)
    {
        var strongestPowers = equippedPowers
            .GroupBy(power => power.Kind)
            .ToDictionary(group => group.Key, group => group.Max(power => power.Value));
        foreach (var removedKind in _powers.Keys.Where(kind => !strongestPowers.ContainsKey(kind)).ToList())
        {
            _powers.Remove(removedKind);
        }

        foreach (var (kind, value) in strongestPowers)
        {
            if (!_powers.TryGetValue(kind, out var power))
            {
                power = _powers[kind] = ItemPower.Create(catalog.GetItemPower(kind));
            }

            power.Value = value;
        }
    }

    public void Advance(float elapsedSeconds)
    {
        foreach (var power in _powers.Values)
        {
            power.Advance(elapsedSeconds);
        }
    }

    public HitPower Sharpen(HitPower hitPower, PowerMoment moment)
    {
        return hitPower with
        {
            Multiplier = hitPower.Multiplier * (1f + _powers.Values.Sum(power => power.FindDamageBonus(moment))),
            CriticalChanceBonus = hitPower.CriticalChanceBonus
                + _powers.Values.Sum(power => power.FindCriticalChanceBonus())
        };
    }

    public SkillProfile Fortify(SkillProfile profile)
    {
        return IsFedByLife(profile)
            ? Strengthen(profile, _powers.Values.Sum(power => power.SkillDamageBonus))
            : profile;
    }

    public SkillProfile Empower(SkillProfile profile)
    {
        return profile.Skill.Kind == SkillKind.Summon
            ? profile
            : Strengthen(Fortify(profile), _powers.Values.Sum(power => power.TakeCastBonus()));
    }

    public bool IsFedByLife(SkillProfile profile)
    {
        return LifeCostFraction > 0f
            && profile.ManaCost > 0f
            && profile.Skill.ResourceCost <= 0f
            && profile.Skill.Kind != SkillKind.Summon;
    }

    public void RecordHit(bool isCritical)
    {
        foreach (var power in _powers.Values)
        {
            power.RecordHit(isCritical);
        }
    }

    public float RecordKill() => _powers.Values.Sum(power => power.RecordKill());

    public void RecordWound()
    {
        foreach (var power in _powers.Values)
        {
            power.RecordWound();
        }
    }

    public void RecordDash()
    {
        foreach (var power in _powers.Values)
        {
            power.RecordDash();
        }
    }

    private static SkillProfile Strengthen(SkillProfile profile, float bonus)
    {
        return bonus <= 0f ? profile : profile with { DamageMultiplier = profile.DamageMultiplier * (1f + bonus) };
    }
}
