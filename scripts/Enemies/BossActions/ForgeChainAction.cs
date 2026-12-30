using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ForgeChainAction : IBossAction
{
    private const float ChainDelay = 0.85f;
    private const float ChainLength = 700f;
    private const float ChainWidth = 54f;
    private const float PullSeconds = 0.6f;
    private const float StompDelay = 0.95f;
    private const float StompRadius = 170f;
    private const float RecoverySeconds = 0.5f;

    private float _elapsedSeconds;
    private bool _hasStomped;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (_elapsedSeconds == 0f)
        {
            Throw(boss, target);
        }

        _elapsedSeconds += elapsedSeconds;
        if (!_hasStomped && _elapsedSeconds >= ChainDelay + PullSeconds)
        {
            _hasStomped = true;
            boss.Unleash(new BlastHazard(boss.GlobalPosition, StompRadius, StompDelay, boss.Traits.BlastDamage));
        }

        return _elapsedSeconds >= ChainDelay + PullSeconds + StompDelay + RecoverySeconds;
    }

    private static void Throw(Boss boss, IEnemyTarget target)
    {
        boss.Announce(Localize("Corrente! Saia da linha ou ele puxa você!"));
        var direction = boss.GlobalPosition.DirectionTo(target.GlobalPosition);
        boss.Unleash(new ForgeChainHazard(
            boss.GlobalPosition,
            boss.GlobalPosition + direction * ChainLength,
            ChainWidth,
            ChainDelay,
            boss.Traits.OrbDamage));
    }
}
