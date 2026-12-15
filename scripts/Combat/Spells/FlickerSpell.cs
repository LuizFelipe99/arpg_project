using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class FlickerSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes) : ISpell
{
    private const float FlickerRange = 480f;
    private const float ArrivalDistance = 26f;
    private const float JumpInterval = 0.25f;
    private const float TravelSeconds = 0.12f;
    private const float ReturnSeconds = 0.25f;
    private const float VanishSafetySeconds = 1f;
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
        var ghost = new FlickerGhost();
        ghost.Initialize(cast.Caster.BodySprite, origin);
        toolkit.AddArea(ghost);
        var vanishId = cast.Caster.Vanish(jumpCount * JumpInterval + ReturnSeconds + VanishSafetySeconds);
        var sequence = new FlickerSequence(origin, target, jumpCount, vanishId, ghost);
        Jump(cast, sequence);
        if (jumpCount > 1)
        {
            toolkit.Repeat(jumpCount - 1, JumpInterval, () => Jump(cast, sequence));
        }
    }

    private void Jump(SkillCast cast, FlickerSequence sequence)
    {
        if (sequence.IsOver || !GodotObject.IsInstanceValid(sequence.Ghost))
        {
            sequence.IsOver = true;
            return;
        }

        if (!cast.Caster.IsAlive || !TryKeepTarget(cast.Caster, sequence))
        {
            Return(cast, sequence);
            return;
        }

        sequence.RemainingJumps--;
        var isLastJump = sequence.RemainingJumps == 0;
        var arrival = FindArrival(sequence);
        sequence.Ghost.TravelTo(arrival, TravelSeconds, () => Strike(cast, sequence, arrival, isLastJump));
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

    private static Vector2 FindArrival(FlickerSequence sequence)
    {
        var targetPosition = sequence.Target.GlobalPosition;
        var side = sequence.Origin.IsEqualApprox(targetPosition)
            ? Vector2.Left
            : targetPosition.DirectionTo(sequence.Origin);
        return targetPosition + side * ArrivalDistance;
    }

    private void Strike(SkillCast cast, FlickerSequence sequence, Vector2 arrival, bool isLastJump)
    {
        if (sequence.IsOver)
        {
            return;
        }

        sequence.Position = arrival;
        toolkit.StrikeWithin(arrival, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
        if (!isLastJump)
        {
            return;
        }

        toolkit.Effects.ShowExplosion(arrival, cast.Profile.Radius, SpellToolkit.GetPalette(cast));
        Return(cast, sequence);
    }

    private void Return(SkillCast cast, FlickerSequence sequence)
    {
        sequence.IsOver = true;
        Finish(cast, sequence.Position);
        var ghost = sequence.Ghost;
        if (!GodotObject.IsInstanceValid(ghost))
        {
            cast.Caster.EndVanish(sequence.VanishId);
            return;
        }

        ghost.TravelTo(sequence.Origin, ReturnSeconds, () =>
        {
            ghost.QueueFree();
            cast.Caster.EndVanish(sequence.VanishId);
        });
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

    private sealed class FlickerSequence(Vector2 origin, Enemy target, int jumpCount, int vanishId, FlickerGhost ghost)
    {
        public Vector2 Origin { get; } = origin;

        public int VanishId { get; } = vanishId;

        public FlickerGhost Ghost { get; } = ghost;

        public Vector2 Position { get; set; } = origin;

        public Enemy Target { get; set; } = target;

        public int RemainingJumps { get; set; } = jumpCount;

        public bool IsOver { get; set; }
    }
}
