using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ShadowStepAction(int stepCount) : IBossAction
{
    private const int PlacementAttempts = 16;
    private const float StepDistance = 235f;
    private const float SlashWidth = 84f;
    private const float SlashDelay = 0.8f;
    private const float RecoverySeconds = 0.9f;

    private int _launchedSteps;
    private float _waitSeconds;
    private Vector2 _landing;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            return false;
        }

        if (_launchedSteps > stepCount)
        {
            return true;
        }

        if (_launchedSteps == 0)
        {
            boss.Announce(Localize("Ele some e corta de outro lado! Saia da linha!"));
        }
        else
        {
            Teleport(boss, _landing);
        }

        if (_launchedSteps < stepCount)
        {
            PrepareSlash(boss, target);
        }

        _waitSeconds = _launchedSteps == stepCount ? RecoverySeconds : SlashDelay;
        _launchedSteps++;
        return false;
    }

    private void PrepareSlash(Boss boss, IEnemyTarget target)
    {
        var origin = FindOrigin(boss, target.GlobalPosition);
        Teleport(boss, origin);
        _landing = FindLanding(boss, origin, origin.DirectionTo(target.GlobalPosition));
        boss.Unleash(new LineBlastHazard(
            origin, _landing, SlashWidth, SlashDelay, boss.Traits.LineDamage, boss.SignatureColor));
    }

    private static Vector2 FindOrigin(Boss boss, Vector2 prey)
    {
        for (var attempt = 0; attempt < PlacementAttempts; attempt++)
        {
            var candidate = prey + Vector2.FromAngle(boss.Random.NextSingle() * Mathf.Tau) * StepDistance;
            if (boss.Layout.IsWalkable(ZoneLayout.ToCell(candidate)))
            {
                return candidate;
            }
        }

        return boss.GlobalPosition;
    }

    private static Vector2 FindLanding(Boss boss, Vector2 origin, Vector2 direction)
    {
        for (var distance = StepDistance * 2f; distance > 0f; distance -= ZoneLayout.CellSize)
        {
            var candidate = origin + direction * distance;
            if (boss.Layout.IsWalkable(ZoneLayout.ToCell(candidate)))
            {
                return candidate;
            }
        }

        return origin;
    }

    private static void Teleport(Boss boss, Vector2 destination)
    {
        boss.Hazards.Effects.EmitBurst(boss.GlobalPosition, boss.SignatureColor, 14, 220f);
        boss.GlobalPosition = destination;
    }
}
