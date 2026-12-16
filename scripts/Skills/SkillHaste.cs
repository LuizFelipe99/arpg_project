namespace ArpgBase.Skills;

public readonly record struct SkillHaste(
    float AttackSpeedBonus,
    float CastSpeedBonus,
    float CooldownReduction,
    float MinimumDowntimeSeconds)
{
    public float FindSpeedBonus(SkillDefinition skill) => skill.UsesAttackSpeed ? AttackSpeedBonus : CastSpeedBonus;
}
