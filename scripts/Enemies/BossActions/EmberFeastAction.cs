using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class EmberFeastAction(int emberCount) : IBossAction
{
    private const float FirstArrivalSeconds = 7f;
    private const float SecondsBetweenArrivals = 1.1f;
    private const float SwallowDistance = 74f;
    private const float InhaleInterval = 1f;
    private const float InhalePull = 42f;
    private const float HealedHealthShare = 0.04f;
    private const float ChokeSeconds = 4.5f;
    private const float RingShare = 0.72f;

    private readonly BossStroll _stroll = new();
    private readonly Dictionary<Enemy, float> _crawlSpeeds = [];
    private bool _hasServed;
    private int _swallowedEmbers;
    private float _secondsUntilInhale;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasServed)
        {
            ServeAtCenter(boss, elapsedSeconds);
            return false;
        }

        Inhale(boss, elapsedSeconds);
        var livingEmbers = _crawlSpeeds.Keys.Where(Boss.IsStanding).ToList();
        foreach (var ember in livingEmbers)
        {
            Crawl(boss, ember, elapsedSeconds);
        }

        return livingEmbers.Count == 0 && Finish(boss);
    }

    private void ServeAtCenter(Boss boss, float elapsedSeconds)
    {
        if (!_stroll.Reach(boss, boss.Layout.Bounds.GetCenter(), elapsedSeconds))
        {
            return;
        }

        _hasServed = true;
        var arrivalSeconds = FirstArrivalSeconds;
        foreach (var ember in boss.SummonMinionsAt(PickSpots(boss)))
        {
            _crawlSpeeds[ember] = ember.GlobalPosition.DistanceTo(boss.GlobalPosition) / arrivalSeconds;
            arrivalSeconds += SecondsBetweenArrivals;
        }

        boss.Announce(Localize("Ignaroth está com fome! Apague as brasas antes que ele coma!"));
    }

    private IEnumerable<Vector2> PickSpots(Boss boss)
    {
        var startAngle = boss.Random.NextSingle() * Mathf.Tau;
        for (var emberIndex = 0; emberIndex < emberCount; emberIndex++)
        {
            var angle = startAngle + Mathf.Tau * emberIndex / emberCount;
            yield return BossArena.FindSpot(boss.Layout, angle, RingShare);
        }
    }

    private void Inhale(Boss boss, float elapsedSeconds)
    {
        _secondsUntilInhale -= elapsedSeconds;
        if (_secondsUntilInhale > 0f)
        {
            return;
        }

        _secondsUntilInhale = InhaleInterval;
        boss.Unleash(new WhirlpoolHazard(boss.GlobalPosition, InhaleInterval, InhalePull, boss.SignatureColor));
    }

    private void Crawl(Boss boss, Enemy ember, float elapsedSeconds)
    {
        ember.GlobalPosition = ember.GlobalPosition.MoveToward(boss.GlobalPosition, _crawlSpeeds[ember] * elapsedSeconds);
        if (ember.GlobalPosition.DistanceTo(boss.GlobalPosition) > SwallowDistance)
        {
            return;
        }

        _swallowedEmbers++;
        boss.Absorb(ember, HealedHealthShare);
        boss.Announce(Localize("Ele comeu uma brasa: recuperou vida e ficou mais rápido!"));
    }

    private bool Finish(Boss boss)
    {
        if (_swallowedEmbers == 0)
        {
            boss.CalmDown();
            boss.Announce(Localize("Ele ficou sem comida! Ataque agora!"));
            boss.PlanAction(new StunnedAction(ChokeSeconds, true));
        }

        return true;
    }
}
