using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using ArpgBase.World;

namespace ArpgBase.Enemies.BossActions;

public sealed class BlizzardAction : IBossAction
{
    private const float DurationSeconds = 10.8f;
    private const float ShelterRadius = 165f;
    private const float RingInterval = 2.4f;
    private const int RingOrbCount = 10;
    private const float StormDamageMultiplier = 0.8f;

    private float _elapsedSeconds;
    private float _timeUntilRing = RingInterval * 1.5f;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        if (_elapsedSeconds == 0f)
        {
            Start(boss);
        }

        _elapsedSeconds += elapsedSeconds;
        _timeUntilRing -= elapsedSeconds;
        if (_timeUntilRing <= 0f)
        {
            _timeUntilRing = RingInterval;
            OrbAction.LaunchRing(boss, RingOrbCount, boss.Random.NextSingle());
        }

        return _elapsedSeconds >= DurationSeconds;
    }

    private static void Start(Boss boss)
    {
        boss.Announce("Nevasca! Acompanhe o abrigo azul!");
        var route = boss.Layout.CrystalCells
            .OrderBy(_ => boss.Random.Next())
            .Select(ZoneLayout.ToPosition)
            .ToList();
        boss.Hazards.Add(new BlizzardHazard(route, ShelterRadius, boss.Traits.OrbDamage * StormDamageMultiplier));
    }
}
