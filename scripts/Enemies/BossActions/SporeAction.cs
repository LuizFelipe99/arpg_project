using ArpgBase.Combat;
using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class SporeAction(float fuseSeconds) : IBossAction
{
    private const float BurstRadius = 230f;
    private const float BurstWarningSeconds = 0.8f;

    private List<Enemy> _spores = [];
    private float _elapsedSeconds;
    private bool _hasSprouted;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasSprouted)
        {
            Sprout(boss);
        }

        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < fuseSeconds)
        {
            boss.Chase(target, elapsedSeconds);
            return _spores.All(spore => !IsGodotAlive(spore));
        }

        Burst(boss, target);
        return true;
    }

    private void Sprout(Boss boss)
    {
        _hasSprouted = true;
        _spores = boss.SummonMinions();
        boss.Announce(Localize($"Esporos! Destrua-os em {fuseSeconds:0} s antes que estourem!"));
    }

    private void Burst(Boss boss, IEnemyTarget target)
    {
        var survivors = _spores.Where(IsGodotAlive).ToList();
        if (survivors.Count == 0)
        {
            return;
        }

        var traits = boss.Traits;
        boss.Hazards.Add(new SporeBurstHazard(
            survivors.Select(spore => spore.GlobalPosition).ToList(), BurstRadius, BurstWarningSeconds, traits.SporeBurstDamage));
        if (target is not Player player)
        {
            return;
        }

        foreach (var spore in survivors)
        {
            spore.Collapse(new DamageHit(0f, false, Vector2.Zero, player, Element.Poison));
        }
    }

    private static bool IsGodotAlive(Enemy spore)
    {
        return GodotObject.IsInstanceValid(spore) && spore.IsAlive && !spore.IsQueuedForDeletion();
    }
}
