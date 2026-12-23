namespace ArpgBase.Enemies;

public enum BossPatternKind
{
    Ember,
    Tide,
    Winter,
    Forge,
    Seismic,
    Void,
    Plague,
    Clockwork,
    Convergence,
    Eclipse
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
    float ShockwaveDamage = 0f,
    float PoolDamage = 0f,
    float PoolRadius = 0f,
    float CollapseDamage = 0f,
    float CloudDamage = 0f,
    float SporeBurstDamage = 0f,
    float ContagionDamage = 0f,
    float RewindDamage = 0f,
    float HandDamage = 0f,
    float SandDamage = 0f,
    float TormentDamage = 0f,
    float TormentRadius = 0f,
    bool IsTormented = false)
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
            ShockwaveDamage = ShockwaveDamage * damageRatio,
            PoolDamage = PoolDamage * damageRatio,
            CollapseDamage = CollapseDamage * damageRatio,
            CloudDamage = CloudDamage * damageRatio,
            SporeBurstDamage = SporeBurstDamage * damageRatio,
            ContagionDamage = ContagionDamage * damageRatio,
            RewindDamage = RewindDamage * damageRatio,
            HandDamage = HandDamage * damageRatio,
            SandDamage = SandDamage * damageRatio,
            TormentDamage = TormentDamage * damageRatio
        };
    }
}
