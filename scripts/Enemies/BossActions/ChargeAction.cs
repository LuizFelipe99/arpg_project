using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ChargeAction : IBossAction
{
    private const float WindupSeconds = 0.95f;
    private const float MaximumChargeSeconds = 1.8f;
    private const float PathWidth = 90f;
    private const float PathLength = 1400f;
    private const float PathStep = 12f;
    private const float HitRadius = 62f;
    private const float PillarStunSeconds = 3.2f;
    private const float WallStunSeconds = 0.8f;

    private Vector2 _direction;
    private float _elapsedSeconds;
    private bool _hasAimed;
    private readonly HashSet<IEnemyTarget> _struckTargets = [];

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasAimed)
        {
            Aim(boss, target);
        }

        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < WindupSeconds)
        {
            return false;
        }

        var collision = boss.Move(_direction * boss.Traits.ChargeSpeed);
        StrikeTargetsInReach(boss);
        if (collision is null)
        {
            return _elapsedSeconds >= WindupSeconds + MaximumChargeSeconds;
        }

        Crash(boss, collision);
        return true;
    }

    private void Aim(Boss boss, IEnemyTarget target)
    {
        _hasAimed = true;
        _direction = boss.GlobalPosition.DirectionTo(target.GlobalPosition);
        var destination = boss.GlobalPosition;
        for (var distance = 0f; distance < PathLength; distance += PathStep)
        {
            var nextPosition = boss.GlobalPosition + _direction * distance;
            if (!boss.Layout.IsWalkable(ZoneLayout.ToCell(nextPosition)))
            {
                break;
            }

            destination = nextPosition;
        }

        boss.Unleash(new ChargePathHazard(boss.GlobalPosition, destination, PathWidth, WindupSeconds));
    }

    private void StrikeTargetsInReach(Boss boss)
    {
        foreach (var target in boss.FindTargetsNear(HitRadius).Where(_struckTargets.Add))
        {
            target.TakeDamage(boss.Traits.LineDamage, boss.Definition.AttackElement);
        }
    }

    private static void Crash(Boss boss, KinematicCollision2D collision)
    {
        var struckCell = ZoneLayout.ToCell(collision.GetPosition() - collision.GetNormal() * 8f);
        var hasHitPillar = boss.Layout.PillarCells.Contains(struckCell);
        if (hasHitPillar)
        {
            boss.Announce(Localize("Atordoado! Ataque agora!"));
        }

        boss.PlanAction(new StunnedAction(hasHitPillar ? PillarStunSeconds : WallStunSeconds, hasHitPillar));
    }
}
