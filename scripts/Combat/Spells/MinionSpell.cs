using ArpgBase.Combat.Visuals;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class MinionSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float FormationRadius = 60f;
    private const float SummoningRadius = 48f;
    private const float SummoningSeconds = 0.8f;

    private readonly Dictionary<Player, List<Minion>> _minionsByCaster = [];

    public void Cast(SkillCast cast)
    {
        var minions = CollectAlive(cast.Caster);
        var limit = Math.Max(1, cast.Profile.Count);
        var palette = SpellToolkit.GetPalette(cast);
        for (var index = 0; index < cast.Profile.Count; index++)
        {
            var minion = new Minion();
            minion.Initialize(cast, toolkit, impactEffects, CreateSlot(index, cast.Profile.Count));
            toolkit.AddArea(minion);
            toolkit.Effects.ShowSpell(new SpellEffectSpec(
                SpellPainters.Summoning, minion.GlobalPosition, SummoningRadius, palette, SummoningSeconds));
            minions.Add(minion);
        }

        while (minions.Count > limit)
        {
            minions[0].Dismiss();
            minions.RemoveAt(0);
        }
    }

    private List<Minion> CollectAlive(Player caster)
    {
        if (!_minionsByCaster.TryGetValue(caster, out var minions))
        {
            minions = [];
            _minionsByCaster[caster] = minions;
        }

        minions.RemoveAll(minion => !GodotObject.IsInstanceValid(minion) || minion.IsExpired);
        return minions;
    }

    private static Vector2 CreateSlot(int index, int count)
    {
        var angle = Mathf.Tau * index / Math.Max(1, count) + Mathf.Pi / 2f;
        return Vector2.FromAngle(angle) * FormationRadius;
    }
}
