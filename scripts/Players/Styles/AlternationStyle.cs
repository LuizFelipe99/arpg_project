using ArpgBase.Combat;
using ArpgBase.Skills;

namespace ArpgBase.Players.Styles;

public sealed class AlternationStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    private Element? _lastElement;

    public override SkillProfile Empower(SkillProfile profile)
    {
        RememberElement(profile.Skill.Element);
        return profile with { DamageMultiplier = profile.DamageMultiplier * DamageMultiplier };
    }

    public override void Reset()
    {
        base.Reset();
        _lastElement = null;
    }

    private void RememberElement(Element element)
    {
        if (_lastElement == element)
        {
            SetCharge(0f);
            return;
        }

        if (_lastElement is not null)
        {
            Gain(1f);
        }

        _lastElement = element;
    }
}
