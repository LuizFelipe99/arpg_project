using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class TentacleSlamAction(int phase) : IBossAction
{
    private const float StripeWidth = 92f;
    private const float WarningSeconds = 1.15f;
    private const float VolleyInterval = 1.25f;

    private int _launchedVolleys;
    private float _timeUntilVolley;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        _timeUntilVolley -= elapsedSeconds;
        if (_timeUntilVolley > 0f)
        {
            return false;
        }

        if (_launchedVolleys == 1 + phase)
        {
            return true;
        }

        LaunchVolley(boss);
        _launchedVolleys++;
        _timeUntilVolley = VolleyInterval;
        return false;
    }

    private void LaunchVolley(Boss boss)
    {
        var bounds = boss.Layout.Bounds;
        var isVertical = _launchedVolleys / 2 % 2 == 0;
        var length = isVertical ? bounds.Size.X : bounds.Size.Y;
        var firstOffset = _launchedVolleys % 2 * StripeWidth + StripeWidth / 2f;
        for (var offset = firstOffset; offset < length; offset += StripeWidth * 2f)
        {
            var origin = isVertical ? new Vector2(offset, 0f) : new Vector2(0f, offset);
            var destination = isVertical ? new Vector2(offset, bounds.End.Y) : new Vector2(bounds.End.X, offset);
            boss.Hazards.Add(new LineBlastHazard(
                origin, destination, StripeWidth * 0.94f, WarningSeconds, boss.Traits.LineDamage, boss.SignatureColor));
        }
    }
}
