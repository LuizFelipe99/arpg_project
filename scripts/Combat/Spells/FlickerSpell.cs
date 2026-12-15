using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class FlickerSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes) : ISpell
{
    private const float SearchRadius = 260f;
    private const float FlickerRange = 480f;
    private const float ArrivalDistance = 26f;
    private const float JumpInterval = 0.07f;
    private const float MinimumVanishSeconds = 0.25f;
    private const float LandingWardSeconds = 3f;

    public void Cast(SkillCast cast)
    {
        var origin = cast.Caster.GlobalPosition;
        var sequence = new FlickerSequence(origin);
        if (FindTarget(cast.Caster, cast.AimPosition, sequence) is not { } target)
        {
            toolkit.Explode(origin, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
            Finish(cast, origin);
            return;
        }

        if (cast.Profile.Transformation != SkillTransformation.ChainingTargets)
        {
            cast.Caster.Vanish(MinimumVanishSeconds);
            var arrival = MoveTo(target, cast, sequence);
            toolkit.Explode(arrival, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
            Finish(cast, arrival);
            ReturnTrail(cast, sequence, origin);
            return;
        }

        var extraJumps = cast.Profile.TransformationCount;
        var sequenceSeconds = JumpInterval * (extraJumps + 1);
        cast.Caster.Vanish(Mathf.Max(MinimumVanishSeconds, sequenceSeconds));
        StrikeQuietly(target, cast, sequence);
        if (extraJumps > 0)
        {
            toolkit.Repeat(extraJumps, JumpInterval, () => FlickerAgain(cast, sequence));
        }

        toolkit.Repeat(1, sequenceSeconds, () => FinishChain(cast, sequence, origin));
    }

    private void FlickerAgain(SkillCast cast, FlickerSequence sequence)
    {
        if (!cast.Caster.IsAlive || FindTarget(cast.Caster, sequence.Position, sequence) is not { } target)
        {
            return;
        }

        StrikeQuietly(target, cast, sequence);
    }

    private void StrikeQuietly(Enemy target, SkillCast cast, FlickerSequence sequence)
    {
        var arrival = MoveTo(target, cast, sequence);
        toolkit.StrikeWithin(arrival, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
    }

    private Vector2 MoveTo(Enemy target, SkillCast cast, FlickerSequence sequence)
    {
        sequence.StruckEnemies.Add(target);
        var departure = sequence.Position;
        var targetPosition = target.GlobalPosition;
        var side = departure.IsEqualApprox(targetPosition)
            ? Vector2.Left
            : targetPosition.DirectionTo(departure);
        var arrival = targetPosition + side * ArrivalDistance;
        toolkit.Effects.ShowTrail(departure, arrival, SpellToolkit.GetPalette(cast));
        sequence.Position = arrival;
        return arrival;
    }

    private void FinishChain(SkillCast cast, FlickerSequence sequence, Vector2 origin)
    {
        if (!cast.Caster.IsAlive)
        {
            return;
        }

        toolkit.Effects.ShowExplosion(sequence.Position, cast.Profile.Radius, SpellToolkit.GetPalette(cast));
        Finish(cast, sequence.Position);
        ReturnTrail(cast, sequence, origin);
    }

    private void Finish(SkillCast cast, Vector2 position)
    {
        if (cast.Profile.WardFraction > 0f)
        {
            cast.Caster.Ward(cast.Profile.WardFraction, Math.Max(LandingWardSeconds, cast.Profile.Duration));
        }

        if (cast.Profile.Transformation != SkillTransformation.RadialShards)
        {
            return;
        }

        secondaryStrikes.LaunchShards(new ShardBurst(position, cast.Direction, Mathf.Tau, null), cast);
    }

    private void ReturnTrail(SkillCast cast, FlickerSequence sequence, Vector2 origin)
    {
        toolkit.Effects.ShowTrail(sequence.Position, origin, SpellToolkit.GetPalette(cast));
    }

    private Enemy? FindTarget(Player caster, Vector2 searchCenter, FlickerSequence sequence)
    {
        return toolkit.FindNearest(searchCenter, SearchRadius)
            .FirstOrDefault(enemy => enemy.IsAlive
                && !sequence.StruckEnemies.Contains(enemy)
                && enemy.GlobalPosition.DistanceTo(caster.GlobalPosition) <= FlickerRange
                && caster.Camera.CanSee(enemy.GlobalPosition));
    }

    private sealed class FlickerSequence(Vector2 position)
    {
        public Vector2 Position { get; set; } = position;

        public HashSet<Enemy> StruckEnemies { get; } = [];
    }
}
