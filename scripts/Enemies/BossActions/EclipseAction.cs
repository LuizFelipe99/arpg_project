using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class EclipseAction(int waveCount) : IBossAction
{
    private const int LightCount = 3;
    private const int RelocationAttempts = 24;
    private const float FirstWarningSeconds = 3.4f;
    private const float NextWarningSeconds = 2.2f;
    private const float RecoverySeconds = 0.9f;
    private const float MinimumRelocation = 210f;
    private const float MaximumRelocation = 320f;

    private int _remainingWaves = waveCount;
    private float _waitSeconds;
    private List<Vector2> _lights = [];

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            return false;
        }

        if (_remainingWaves == 0)
        {
            return true;
        }

        DarkenArena(boss);
        return false;
    }

    private void DarkenArena(Boss boss)
    {
        var isFirstWave = _lights.Count == 0;
        var warningSeconds = isFirstWave ? FirstWarningSeconds : NextWarningSeconds;
        _lights = isFirstWave ? PickFirstLights(boss) : _lights.Select(light => Relocate(boss, light)).ToList();
        _remainingWaves--;
        _waitSeconds = _remainingWaves == 0 ? warningSeconds + RecoverySeconds : warningSeconds;
        var traits = boss.Traits;
        boss.Hazards.Add(new EclipseHazard(_lights, traits.SafeZoneRadius, warningSeconds, traits.SweepDamage));
        boss.Announce(isFirstWave ? Localize("ECLIPSE! Corra para a luz!") : Localize("As luzes mudaram de lugar!"));
    }

    private static List<Vector2> PickFirstLights(Boss boss)
    {
        return boss.Layout.CrystalCells
            .OrderBy(_ => boss.Random.Next())
            .Take(LightCount)
            .Select(ZoneLayout.ToPosition)
            .ToList();
    }

    private static Vector2 Relocate(Boss boss, Vector2 light)
    {
        for (var attempt = 0; attempt < RelocationAttempts; attempt++)
        {
            var direction = Vector2.FromAngle(boss.Random.NextSingle() * Mathf.Tau);
            var distance = Mathf.Lerp(MinimumRelocation, MaximumRelocation, boss.Random.NextSingle());
            var candidate = light + direction * distance;
            if (boss.Layout.IsWalkable(ZoneLayout.ToCell(candidate)))
            {
                return candidate;
            }
        }

        return light;
    }
}
