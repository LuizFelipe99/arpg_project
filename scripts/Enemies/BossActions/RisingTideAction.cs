using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class RisingTideAction(int tideCount) : IBossAction
{
    private const float Coverage = 0.6f;
    private const float SecondsBetweenTides = 10.5f;
    private const float ActionSeconds = 3f;

    private static readonly Vector2[] InwardDirections = [Vector2.Right, Vector2.Left, Vector2.Down, Vector2.Up];

    private int _raisedTides;
    private float _waitSeconds;
    private int _directionIndex;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            boss.Chase(target, elapsedSeconds);
            return false;
        }

        if (_raisedTides == tideCount)
        {
            return true;
        }

        RaiseTide(boss);
        return false;
    }

    private void RaiseTide(Boss boss)
    {
        _directionIndex = _raisedTides == 0 ? boss.Random.Next(InwardDirections.Length) : _directionIndex ^ 1;
        boss.Announce(Localize("A água está subindo! Corra para o lado seco!"));
        boss.Unleash(new RisingTideHazard(
            boss.Layout.Bounds.GetCenter(), InwardDirections[_directionIndex], Coverage, boss.Traits.OrbDamage));
        _raisedTides++;
        _waitSeconds = _raisedTides == tideCount ? ActionSeconds : SecondsBetweenTides;
    }
}
