using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ShadowEchoAction(int echoCount) : IBossAction
{
    private const float LanternOffsetInCells = 6f;
    private const float DurationSeconds = 13f;
    private const float ExposedSeconds = 5f;
    private const float FirstSlashSeconds = 2.4f;
    private const float SecondsBetweenSlashes = 2.6f;
    private const float SlashDelay = 1f;
    private const float SlashLength = 620f;
    private const float SlashWidth = 58f;

    private readonly Dictionary<IEnemyTarget, EchoTrail> _trails = [];
    private ShadowLanterns? _lanterns;
    private float _elapsedSeconds;
    private float _secondsUntilSlash = FirstSlashSeconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _lanterns ??= Summon(boss);
        _elapsedSeconds += elapsedSeconds;
        if (HasBurnedEcho(boss, _lanterns, elapsedSeconds))
        {
            boss.Announce(Localize("A sombra queimou! Ataque agora!"));
            boss.PlanAction(new StunnedAction(ExposedSeconds, true));
            return true;
        }

        boss.Chase(target, elapsedSeconds);
        Slash(boss, target, elapsedSeconds);
        return _elapsedSeconds >= DurationSeconds;
    }

    private ShadowLanterns Summon(Boss boss)
    {
        var center = boss.Layout.Bounds.GetCenter();
        var offset = new Vector2(LanternOffsetInCells * ZoneLayout.CellSize, 0f);
        var lanterns = new ShadowLanterns([center - offset, center + offset]);
        boss.Unleash(new ShadowEchoHazard(lanterns.Positions, echoCount, DurationSeconds, boss.Traits.BlastDamage));
        boss.Announce(Localize("Sua sombra persegue você! Leve-a até a lanterna acesa!"));
        return lanterns;
    }

    private bool HasBurnedEcho(Boss boss, ShadowLanterns lanterns, float elapsedSeconds)
    {
        var hasBurned = false;
        foreach (var owner in boss.FindTargetsNear(float.MaxValue).Where(owner => owner is not IDecoy))
        {
            if (!_trails.TryGetValue(owner, out var trail))
            {
                trail = new EchoTrail(ShadowEchoHazard.FindDelay(echoCount));
                _trails[owner] = trail;
            }

            trail.Record(owner.GlobalPosition, elapsedSeconds);
            hasBurned |= Enumerable.Range(0, echoCount).Any(echoIndex =>
                trail.FindPosition(ShadowEchoHazard.FindDelay(echoIndex)) is { } echo
                && lanterns.IsBurning(echo, _elapsedSeconds));
        }

        return hasBurned;
    }

    private void Slash(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _secondsUntilSlash -= elapsedSeconds;
        if (_secondsUntilSlash > 0f)
        {
            return;
        }

        _secondsUntilSlash = SecondsBetweenSlashes;
        var direction = boss.GlobalPosition.DirectionTo(target.GlobalPosition);
        boss.Unleash(new LineBlastHazard(
            boss.GlobalPosition,
            boss.GlobalPosition + direction * SlashLength,
            SlashWidth,
            SlashDelay,
            boss.Traits.LineDamage,
            boss.SignatureColor));
    }
}
