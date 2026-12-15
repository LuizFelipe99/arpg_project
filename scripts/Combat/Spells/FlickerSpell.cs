using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class FlickerSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes) : ISpell
{
    private const float FlickerRange = 480f;
    private const float ArrivalDistance = 26f;
    private const float JumpInterval = 0.12f;
    private const float MinimumVanishSeconds = 0.25f;
    private const float LandingWardSeconds = 3f;

    public void Cast(SkillCast cast)
    {
        var origin = cast.Caster.GlobalPosition;
        if (FindNearestTarget(cast.Caster) is not { } target)
        {
            toolkit.Explode(origin, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
            Finish(cast, origin);
            return;
        }

        var jumpCount = 1 + (cast.Profile.Transformation == SkillTransformation.ChainingTargets
            ? cast.Profile.TransformationCount
            : 0);
        var vanishId = cast.Caster.Vanish(Mathf.Max(MinimumVanishSeconds, JumpInterval * jumpCount));
        var sequence = new FlickerSequence(origin, target, jumpCount, vanishId);
        Jump(cast, sequence);
        if (jumpCount > 1)
        {
            toolkit.Repeat(jumpCount - 1, JumpInterval, () => Jump(cast, sequence));
        }
    }

    private void Jump(SkillCast cast, FlickerSequence sequence)
    {
        if (sequence.IsOver)
        {
            return;
        }

        if (!cast.Caster.IsAlive || !TryKeepTarget(cast.Caster, sequence))
        {
            End(cast, sequence);
            return;
        }

        StrikeTarget(cast, sequence);
        sequence.RemainingJumps--;
        if (sequence.RemainingJumps > 0)
        {
            return;
        }

        toolkit.Effects.ShowExplosion(sequence.Position, cast.Profile.Radius, SpellToolkit.GetPalette(cast));
        End(cast, sequence);
    }

    private bool TryKeepTarget(Player caster, FlickerSequence sequence)
    {
        if (sequence.Target.IsAlive)
        {
            return true;
        }

        if (FindNearestTarget(caster) is not { } nextTarget)
        {
            return false;
        }

        sequence.Target = nextTarget;
        return true;
    }

    private void StrikeTarget(SkillCast cast, FlickerSequence sequence)
    {
        var departure = sequence.Position;
        var targetPosition = sequence.Target.GlobalPosition;
        var side = sequence.Origin.IsEqualApprox(targetPosition)
            ? Vector2.Left
            : targetPosition.DirectionTo(sequence.Origin);
        var arrival = targetPosition + side * ArrivalDistance;
        if (!departure.IsEqualApprox(arrival))
        {
            toolkit.Effects.ShowTrail(departure, arrival, SpellToolkit.GetPalette(cast));
        }

        sequence.Position = arrival;
        toolkit.StrikeWithin(arrival, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
    }

    private void End(SkillCast cast, FlickerSequence sequence)
    {
        sequence.IsOver = true;
        Finish(cast, sequence.Position);
        toolkit.Effects.ShowTrail(sequence.Position, sequence.Origin, SpellToolkit.GetPalette(cast));
        cast.Caster.EndVanish(sequence.VanishId);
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

    private Enemy? FindNearestTarget(Player caster)
    {
        return toolkit.FindNearest(caster.GlobalPosition, FlickerRange)
            .FirstOrDefault(enemy => enemy.IsAlive && caster.Camera.CanSee(enemy.GlobalPosition));
    }

    private sealed class FlickerSequence(Vector2 origin, Enemy target, int jumpCount, int vanishId)
    {
        public int VanishId { get; } = vanishId;

        public Vector2 Origin { get; } = origin;

        public Vector2 Position { get; set; } = origin;

        public Enemy Target { get; set; } = target;

        public int RemainingJumps { get; set; } = jumpCount;

        public bool IsOver { get; set; }
    }
}
