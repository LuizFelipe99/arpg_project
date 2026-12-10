using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using ArpgBase.World;

namespace ArpgBase.Enemies.BossActions;

public sealed class CataclysmAction : IBossAction
{
    private const float WarningSeconds = 3.2f;
    private const float RecoverySeconds = 0.8f;
    private const int SafeZoneCount = 3;

    private float _elapsedSeconds;
    private bool _hasStarted;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        if (!_hasStarted)
        {
            Start(boss);
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= WarningSeconds + RecoverySeconds;
    }

    private void Start(Boss boss)
    {
        _hasStarted = true;
        var safePositions = boss.Layout.CrystalCells
            .OrderBy(_ => boss.Random.Next())
            .Take(SafeZoneCount)
            .Select(ZoneLayout.ToPosition)
            .ToList();
        var traits = boss.Traits;
        boss.Hazards.Add(new CataclysmHazard(
            safePositions, traits.SafeZoneRadius, WarningSeconds, traits.SweepDamage));
        boss.Announce("CATACLISMO! Corra para um círculo azul!");
    }
}
