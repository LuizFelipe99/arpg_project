using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class SnuffFiresAction(int frozenFireLimit) : IBossAction
{
    private const float ActionSeconds = 1f;
    private const float SameSpotDistance = 40f;

    private float _elapsedSeconds;
    private bool _hasSnuffed;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasSnuffed)
        {
            Snuff(boss);
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= ActionSeconds;
    }

    private void Snuff(Boss boss)
    {
        _hasSnuffed = true;
        var fires = BitingColdAction.FindFires(boss);
        var litFires = fires.Where(fire => !boss.Hazards.HasMinionAt(fire, SameSpotDistance)).ToList();
        var frozenCount = fires.Count - litFires.Count;
        var chosenFires = litFires
            .OrderBy(_ => boss.Random.Next())
            .Take(Math.Max(0, frozenFireLimit - frozenCount))
            .ToList();
        if (chosenFires.Count == 0)
        {
            return;
        }

        boss.SummonMinionsAt(chosenFires);
        boss.Announce(Localize("Ela congelou as fogueiras! Quebre o gelo para acender de novo!"));
    }
}
