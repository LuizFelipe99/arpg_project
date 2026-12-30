using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class HammerCrackAction(int strikeCount, int cracksPerStrike) : IBossAction
{
    private const float WarningSeconds = 0.9f;
    private const float SecondsBetweenStrikes = 0.95f;
    private const float HeatHaste = 0.3f;
    private const float CrackLength = 760f;
    private const float CrackWidth = 66f;
    private const float CrackSpread = 0.5f;
    private const float FireSpacing = 56f;
    private const float FireRadius = 32f;
    private const float FireSeconds = 4.5f;

    private int _launchedStrikes;
    private float _waitSeconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            boss.Chase(target, elapsedSeconds);
            return false;
        }

        if (_launchedStrikes == strikeCount)
        {
            return true;
        }

        Strike(boss, target);
        return false;
    }

    private void Strike(Boss boss, IEnemyTarget target)
    {
        var haste = 1f - HeatHaste * boss.Heat;
        var aimedAngle = boss.GlobalPosition.AngleToPoint(target.GlobalPosition);
        for (var crackIndex = 0; crackIndex < cracksPerStrike; crackIndex++)
        {
            var spread = (crackIndex - (cracksPerStrike - 1) / 2f) * CrackSpread;
            OpenCrack(boss, Vector2.FromAngle(aimedAngle + spread), WarningSeconds * haste);
        }

        _launchedStrikes++;
        _waitSeconds = SecondsBetweenStrikes * haste;
    }

    private static void OpenCrack(Boss boss, Vector2 direction, float warningSeconds)
    {
        var spots = new List<Vector2>();
        for (var distance = FireSpacing; distance < CrackLength; distance += FireSpacing)
        {
            var spot = boss.GlobalPosition + direction * distance;
            if (!boss.Layout.IsWalkable(ZoneLayout.ToCell(spot)))
            {
                break;
            }

            spots.Add(spot);
        }

        if (spots.Count == 0)
        {
            return;
        }

        boss.Unleash(new LineBlastHazard(
            boss.GlobalPosition, spots[^1], CrackWidth, warningSeconds, boss.Traits.LineDamage, boss.SignatureColor));
        boss.Unleash(new BurningGroundHazard(spots, FireRadius, warningSeconds, FireSeconds, boss.Traits.OrbDamage));
    }
}
