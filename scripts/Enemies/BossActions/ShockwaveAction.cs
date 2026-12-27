using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class ShockwaveAction : IBossAction
{
    private const int MinimumRocks = 3;
    private const int CoverStones = 5;
    private const float WindupSeconds = 2.4f;
    private const float WaveSpeed = 650f;
    private const float ExposedSeconds = 3.5f;

    private float _waitSeconds;
    private float _waveSeconds;
    private bool _hasPrepared;
    private bool _hasStruck;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasPrepared)
        {
            Prepare(boss, target);
        }

        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            return false;
        }

        if (!_hasStruck)
        {
            Strike(boss);
        }

        _waveSeconds -= elapsedSeconds;
        if (_waveSeconds > 0f)
        {
            return false;
        }

        boss.Announce(Localize($"{boss.Definition.Name.Split(',')[0]} está exposto! Ataque agora!"));
        boss.PlanAction(new StunnedAction(ExposedSeconds, true));
        return true;
    }

    private void Prepare(Boss boss, IEnemyTarget target)
    {
        _hasPrepared = true;
        if (boss.Hazards.Rocks.Count >= MinimumRocks)
        {
            return;
        }

        new StalactiteAction(CoverStones).Advance(boss, target, 0f);
        _waitSeconds = StalactiteAction.ImpactDelay + 0.3f;
    }

    private void Strike(Boss boss)
    {
        _hasStruck = true;
        var reach = boss.Layout.Bounds.Size.Length();
        boss.Hazards.Add(new ShockwaveHazard(boss.GlobalPosition, WindupSeconds, boss.Traits.ShockwaveDamage, WaveSpeed, reach));
        boss.Announce(Localize("ONDA DE CHOQUE! Esconda-se atrás de uma rocha!"));
        _waveSeconds = WindupSeconds + reach / WaveSpeed;
    }
}
