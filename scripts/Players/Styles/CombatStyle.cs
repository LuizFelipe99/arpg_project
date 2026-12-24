using ArpgBase.Combat;
using ArpgBase.Skills;

namespace ArpgBase.Players.Styles;

public abstract class CombatStyle(CombatStyleDefinition definition)
{
    private float _secondsSinceGain;

    public CombatStyleDefinition Definition => definition;
    public float Charge { get; private set; }
    public float Fraction => Charge / definition.MaximumCharge;
    public float DamageTakenMultiplier => 1f - Charge * definition.DamageReductionPerCharge;
    public float BlockChanceBonus => Charge * definition.BlockChancePerCharge;
    public float AttackSpeedMultiplier => 1f + Charge * definition.AttackSpeedPerCharge;
    public float MoveSpeedMultiplier => 1f + Charge * definition.MoveSpeedPerCharge;

    protected float DamageMultiplier => 1f + Charge * definition.DamagePerCharge;

    public static CombatStyle Create(CombatStyleDefinition definition)
    {
        return definition.Kind switch
        {
            CombatStyleKind.Alternation => new AlternationStyle(definition),
            CombatStyleKind.SoulHarvest => new SoulHarvestStyle(definition),
            CombatStyleKind.Command => new CommandStyle(definition),
            CombatStyleKind.Surrounded => new SurroundedStyle(definition),
            CombatStyleKind.Retribution => new RetributionStyle(definition),
            CombatStyleKind.Duel => new DuelStyle(definition),
            CombatStyleKind.Barrage => new BarrageStyle(definition),
            CombatStyleKind.Momentum => new MomentumStyle(definition),
            CombatStyleKind.Aim => new AimStyle(definition),
            _ => throw new ArgumentOutOfRangeException(nameof(definition), definition.Kind, null)
        };
    }

    public virtual void Advance(StyleMoment moment)
    {
        _secondsSinceGain += moment.ElapsedSeconds;
        if (_secondsSinceGain <= definition.HoldSeconds)
        {
            return;
        }

        Lose(definition.LossPerSecond * moment.ElapsedSeconds);
    }

    public virtual void Observe(StyleSurroundings surroundings)
    {
    }

    public virtual SkillProfile Empower(SkillProfile profile) => profile;

    public virtual HitPower EmpowerAttack(HitPower power) => power;

    public virtual HitPower Sharpen(HitPower power, StrikeTarget target) => power;

    public virtual void RecordStrike(StrikeTarget target)
    {
    }

    public virtual void RecordKill(StrikeTarget target)
    {
    }

    public virtual void RecordBlock()
    {
    }

    public virtual void RecordWound(float lifePercent)
    {
    }

    public virtual void Reset()
    {
        Charge = 0f;
    }

    protected void Gain(float amount)
    {
        _secondsSinceGain = 0f;
        SetCharge(Charge + amount);
    }

    protected void Lose(float amount) => SetCharge(Charge - amount);

    protected void SetCharge(float charge) => Charge = Math.Clamp(charge, 0f, definition.MaximumCharge);
}
