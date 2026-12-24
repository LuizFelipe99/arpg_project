using ArpgBase.Combat;

namespace ArpgBase.Players.Styles;

public sealed class DuelStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    private const float KeptChargeAfterKill = 0.5f;
    private const float GuaranteedCritical = 1f;

    private StrikeTarget? _rival;
    private bool _hasRiposte;

    public override void Advance(StyleMoment moment)
    {
        base.Advance(moment);
        if (Charge > 0f)
        {
            return;
        }

        _rival = null;
    }

    public override HitPower Sharpen(HitPower power, StrikeTarget target)
    {
        var sharpenedPower = _hasRiposte
            ? power with { CriticalChanceBonus = power.CriticalChanceBonus + GuaranteedCritical }
            : power;
        return IsRival(target)
            ? sharpenedPower with { Multiplier = sharpenedPower.Multiplier * DamageMultiplier }
            : sharpenedPower;
    }

    public override void RecordStrike(StrikeTarget target)
    {
        _hasRiposte = false;
        if (_rival is not { } rival || target.Toughness > rival.Toughness)
        {
            _rival = target;
        }

        if (!IsRival(target))
        {
            return;
        }

        Gain(1f);
    }

    public override void RecordKill(StrikeTarget target)
    {
        if (!IsRival(target))
        {
            return;
        }

        _rival = null;
        SetCharge(MathF.Floor(Charge * KeptChargeAfterKill));
    }

    public override void RecordBlock() => _hasRiposte = true;

    public override void Reset()
    {
        base.Reset();
        _rival = null;
        _hasRiposte = false;
    }

    private bool IsRival(StrikeTarget target) => ReferenceEquals(_rival?.Identity, target.Identity);
}
