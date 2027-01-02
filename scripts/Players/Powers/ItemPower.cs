using ArpgBase.Items;

namespace ArpgBase.Players.Powers;

public abstract class ItemPower(ItemPowerDefinition definition)
{
    public ItemPowerDefinition Definition => definition;
    public float Value { get; set; }
    public virtual float Charge => 0f;
    public virtual float MaximumCharge => definition.MaximumCharge;
    public virtual float LifeCostFraction => 0f;
    public virtual float SkillDamageBonus => 0f;

    public static ItemPower Create(ItemPowerDefinition definition)
    {
        return definition.Kind switch
        {
            ItemPowerKind.Revenge => new RevengePower(definition),
            ItemPowerKind.Acrobat => new AcrobatPower(definition),
            ItemPowerKind.Frenzy => new FrenzyPower(definition),
            ItemPowerKind.Precision => new PrecisionPower(definition),
            ItemPowerKind.Crescendo => new CrescendoPower(definition),
            ItemPowerKind.TimeHarvest => new TimeHarvestPower(definition),
            ItemPowerKind.BloodPact => new BloodPactPower(definition),
            _ => new ConditionalPower(definition)
        };
    }

    public virtual float FindDamageBonus(PowerMoment moment) => 0f;

    public virtual float FindCriticalChanceBonus() => 0f;

    public virtual float TakeCastBonus() => 0f;

    public virtual float RecordKill() => 0f;

    public virtual void Advance(float elapsedSeconds)
    {
    }

    public virtual void RecordHit(bool isCritical)
    {
    }

    public virtual void RecordWound()
    {
    }

    public virtual void RecordDash()
    {
    }
}
