namespace ArpgBase.Enemies;

public enum BossPatternKind
{
    Ember,
    Tide,
    Winter,
    Forge,
    Seismic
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
    int RewardCount,
    float LeapDamage = 0f,
    float LeapRadius = 0f,
    float QuakeRadius = 0f,
    float ParalysisSeconds = 0f,
    float ShockwaveDamage = 0f)
{
    public BossDefinition Strengthen(float damageRatio)
    {
        return this with
        {
            BlastDamage = BlastDamage * damageRatio,
            LineDamage = LineDamage * damageRatio,
            OrbDamage = OrbDamage * damageRatio,
            SweepDamage = SweepDamage * damageRatio,
            LeapDamage = LeapDamage * damageRatio,
            ShockwaveDamage = ShockwaveDamage * damageRatio
        };
    }
}
