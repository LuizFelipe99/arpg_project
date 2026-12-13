namespace ArpgBase.Enemies;

public enum BossPatternKind
{
    Ember,
    Tide,
    Winter,
    Forge
}

public sealed record BossDefinition(
    string EnemyId,
    BossPatternKind Pattern,
    string MinionEnemyId,
    string ShieldMessage,
    string ColorHex,
    float BlastDamage,
    float BlastRadius,
    int BlastCount,
    float LineDamage,
    float ChargeSpeed,
    float OrbDamage,
    int OrbCount,
    float SweepDamage,
    float SafeZoneRadius,
    int MinionCount,
    int RewardCount)
{
    public BossDefinition Strengthen(float damageRatio)
    {
        return this with
        {
            BlastDamage = BlastDamage * damageRatio,
            LineDamage = LineDamage * damageRatio,
            OrbDamage = OrbDamage * damageRatio,
            SweepDamage = SweepDamage * damageRatio
        };
    }
}
