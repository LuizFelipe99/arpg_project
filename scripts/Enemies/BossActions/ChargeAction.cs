using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ChargeAction(int followingCharges = 0, bool leavesFire = false) : IBossAction
{
    private const float WindupSeconds = 0.95f;
    private const float MaximumChargeSeconds = 1.8f;
    private const float PathWidth = 90f;
    private const float PathLength = 1400f;
    private const float PathStep = 12f;
    private const float HitRadius = 62f;
    private const float PillarStunSeconds = 3.2f;
    private const float WallStunSeconds = 0.8f;
    private const float FireSpacing = 58f;
    private const float FireRadius = 38f;
    private const float FireWarningSeconds = 0.5f;
    private const float FireSeconds = 6f;
    private const int MaximumFireSpots = 24;

    private Vector2 _origin;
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

        var collision = boss.Move(_direction * boss.Traits.ChargeSpeed * boss.FurySpeedMultiplier);
        StrikeTargetsInReach(boss);
        if (collision is null)
        {
            return _elapsedSeconds >= WindupSeconds + MaximumChargeSeconds && Finish(boss, false);
        }

        return Finish(boss, HasHitPillar(boss, collision));
    }

    private void Aim(Boss boss, IEnemyTarget target)
    {
        _hasAimed = true;
        _origin = boss.GlobalPosition;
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

        if (boss.Phase == 1)
        {
            boss.Announce(Localize("Investida! Faça-o bater em um pilar!"));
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

    private bool Finish(Boss boss, bool hasHitPillar)
    {
        if (leavesFire)
        {
            IgnitePath(boss);
        }

        if (hasHitPillar)
        {
            boss.Announce(Localize("Atordoado! Ataque agora!"));
            boss.PlanAction(new StunnedAction(PillarStunSeconds, true));
            return true;
        }

        boss.PlanAction(followingCharges > 0
            ? new ChargeAction(followingCharges - 1, leavesFire)
            : new StunnedAction(WallStunSeconds, false));
        return true;
    }

    private void IgnitePath(Boss boss)
    {
        var length = _origin.DistanceTo(boss.GlobalPosition);
        var spotCount = Math.Min(MaximumFireSpots, (int)(length / FireSpacing));
        if (spotCount == 0)
        {
            return;
        }

        var spots = Enumerable.Range(0, spotCount).Select(spotIndex => _origin + _direction * FireSpacing * spotIndex).ToList();
        boss.Unleash(new BurningGroundHazard(spots, FireRadius, FireWarningSeconds, FireSeconds, boss.Traits.OrbDamage));
    }

    private static bool HasHitPillar(Boss boss, KinematicCollision2D collision)
    {
        var struckCell = ZoneLayout.ToCell(collision.GetPosition() - collision.GetNormal() * 8f);
        return boss.Layout.PillarCells.Contains(struckCell);
    }
}
