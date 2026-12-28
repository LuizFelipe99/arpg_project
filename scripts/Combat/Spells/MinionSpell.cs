using ArpgBase.Combat.Visuals;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class MinionSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float SummoningRadius = 48f;
    private const float SummoningSeconds = 0.8f;

    private readonly HashSet<Player> _summoners = [];

    public void Cast(SkillCast cast)
    {
        var skill = cast.Profile.Skill;
        cast.Caster.Minions.BeginSummoning(skill, cast.Caster.Character.Skills.CreateProfile(skill));
        _summoners.Add(cast.Caster);
        foreach (var orders in CreateOrders(cast))
        {
            for (var index = 0; index < orders.Squad.Count; index++)
            {
                Raise(orders, index);
            }
        }
    }

    public void FollowCharacterChanges()
    {
        _summoners.RemoveWhere(summoner => !GodotObject.IsInstanceValid(summoner));
        foreach (var summoner in _summoners)
        {
            FollowCharacterChanges(summoner);
        }
    }

    public void Reconcile(Player summoner, SkillDefinition skill, int generation, IReadOnlySet<MinionKey> standingKeys)
    {
        var roster = summoner.Minions;
        var profile = summoner.Character.Skills.CreateProfile(skill);
        roster.AdoptGeneration(skill, profile, generation);
        _summoners.Add(summoner);
        foreach (var minion in roster.Standing.Where(minion => !standingKeys.Contains(minion.Key)))
        {
            minion.Dismiss();
        }

        var presentKeys = roster.Standing.Select(minion => minion.Key).ToHashSet();
        var missingKeys = standingKeys.Where(key => !presentKeys.Contains(key) && !roster.HasFallen(key)).ToList();
        if (missingKeys.Count == 0)
        {
            return;
        }

        foreach (var orders in CreateOrders(CreateSilentCast(summoner, profile)))
        {
            foreach (var key in missingKeys.Where(key => Includes(orders.Squad, key)))
            {
                Raise(orders, key.Index);
            }
        }
    }

    private void FollowCharacterChanges(Player summoner)
    {
        var roster = summoner.Minions;
        if (roster.Skill is not { } skill)
        {
            return;
        }

        var skills = summoner.Character.Skills;
        var profile = skills.IsLearned(skill.Id) ? skills.CreateProfile(skill) : null;
        if (ReferenceEquals(profile, roster.Profile))
        {
            return;
        }

        roster.AdoptProfile(profile);
        var currentOrders = profile is null ? [] : CreateOrders(CreateSilentCast(summoner, profile));
        foreach (var minion in roster.Standing)
        {
            if (currentOrders.Find(orders => Includes(orders.Squad, minion.Key)) is { } orders)
            {
                minion.Follow(orders);
                continue;
            }

            minion.Dismiss();
        }
    }

    private static bool Includes(MinionSquad squad, MinionKey key)
    {
        return squad.Definition.Id == key.DefinitionId && key.Index < squad.Count;
    }

    private static SkillCast CreateSilentCast(Player summoner, SkillProfile profile)
    {
        return new SkillCast(summoner, profile, summoner.GlobalPosition, Vector2.Right, summoner.GlobalPosition);
    }

    private void Raise(MinionOrders orders, int index)
    {
        var minion = new Minion();
        minion.Initialize(orders, index, toolkit);
        toolkit.AddArea(minion);
        toolkit.Effects.ShowSpell(new SpellEffectSpec(
            SpellPainters.Summoning,
            minion.GlobalPosition,
            SummoningRadius,
            SpellToolkit.GetPalette(orders.Cast),
            SummoningSeconds));
    }

    private List<MinionOrders> CreateOrders(SkillCast cast)
    {
        return cast.Profile.Squads.Select(squad => CreateOrders(cast, squad)).ToList();
    }

    private MinionOrders CreateOrders(SkillCast cast, MinionSquad squad)
    {
        var definition = squad.Definition;
        var skill = cast.Profile.Skill;
        var squadCast = cast with
        {
            Profile = cast.Profile with
            {
                Skill = skill with { Visual = definition.MissileVisual ?? skill.Visual },
                DamageMultiplier = cast.Profile.DamageMultiplier * definition.DamageRatio
            }
        };
        return new MinionOrders(squadCast, squad, CreateAttack(squadCast, definition));
    }

    private IMinionAttack CreateAttack(SkillCast cast, MinionDefinition definition)
    {
        return definition.IsRanged
            ? new RangedMinionAttack(cast, definition, toolkit, impactEffects)
            : new MeleeMinionAttack(cast, toolkit, impactEffects);
    }
}
