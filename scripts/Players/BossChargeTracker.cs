using ArpgBase.Enemies;

namespace ArpgBase.Players;

public sealed class BossChargeTracker(EffectPotionBelt belt)
{
    private const int TenthsPerFight = 10;

    private Boss? _trackedBoss;
    private int _rewardedTenths;

    public void Track(Boss? boss)
    {
        if (boss != _trackedBoss)
        {
            _trackedBoss = boss;
            _rewardedTenths = CountRemovedTenths(boss);
            return;
        }

        var removedTenths = CountRemovedTenths(boss);
        if (removedTenths <= _rewardedTenths)
        {
            _rewardedTenths = removedTenths;
            return;
        }

        belt.AddCharges((removedTenths - _rewardedTenths) * belt.Rules.ChargesPerBossTenth);
        _rewardedTenths = removedTenths;
    }

    private static int CountRemovedTenths(Boss? boss)
    {
        if (boss is null || !Godot.GodotObject.IsInstanceValid(boss))
        {
            return 0;
        }

        var removedRatio = boss.IsAlive ? 1f - boss.HealthRatio : 1f;
        return (int)MathF.Floor(removedRatio * TenthsPerFight + 0.0001f);
    }
}
