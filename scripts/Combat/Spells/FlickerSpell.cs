using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class FlickerSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float AdvanceStopDistance = 55f;
    private const float ArrivalDistance = 26f;
    private const float JumpInterval = 0.25f;
    private const float TravelSeconds = 0.12f;
    private const float RejoinSeconds = 0.25f;
    private const float VanishSafetySeconds = 1f;
    private const float LandingWardSeconds = 3f;

    public void Cast(SkillCast cast)
    {
        var origin = cast.Caster.GlobalPosition;
        if (FindNearestTarget(cast) is not { } target)
        {
            toolkit.Effects.PlayImpact(origin, cast.Profile.Radius, ImpactStyles.For(cast.Profile.Skill));
            toolkit.StrikeReachable(origin, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
            Finish(cast, origin);
            return;
        }

        var jumpCount = 1 + cast.Profile.FindCount(SkillTransformation.ChainingTargets);
        var ghost = new FlickerGhost();
        ghost.Initialize(cast.Caster.BodySprite, origin);
        toolkit.AddArea(ghost);
        var advanceSeconds = (jumpCount - 1) * JumpInterval + TravelSeconds + RejoinSeconds;
        var vanishId = cast.Caster.Vanish(
            advanceSeconds + VanishSafetySeconds, CalculateAdvance(cast, target), advanceSeconds);
        var sequence = new FlickerSequence(origin, target, jumpCount, vanishId, ghost);
        Jump(cast, sequence);
        if (jumpCount > 1)
        {
            toolkit.Repeat(jumpCount - 1, JumpInterval, () => Jump(cast, sequence));
        }
    }

    private static Vector2 CalculateAdvance(SkillCast cast, Enemy target)
    {
        var offset = target.GlobalPosition - cast.Caster.GlobalPosition;
        var distance = Mathf.Clamp(offset.Length() - AdvanceStopDistance, 0f, cast.Profile.Skill.AdvanceDistance);
        return offset.Normalized() * distance;
    }

    private void Jump(SkillCast cast, FlickerSequence sequence)
    {
        if (sequence.IsOver || !GodotObject.IsInstanceValid(sequence.Ghost))
        {
            sequence.IsOver = true;
            return;
        }

        if (!cast.Caster.IsAlive || !TryKeepTarget(cast, sequence))
        {
            Rejoin(cast, sequence);
            return;
        }

        sequence.RemainingJumps--;
        var isLastJump = sequence.RemainingJumps == 0;
        var arrival = FindArrival(sequence);
        sequence.Ghost.TravelTo(arrival, TravelSeconds, () => Strike(cast, sequence, arrival, isLastJump));
    }

    private bool TryKeepTarget(SkillCast cast, FlickerSequence sequence)
    {
        if (sequence.Target.IsAlive && toolkit.CanReach(cast.Caster.GlobalPosition, sequence.Target))
        {
            return true;
        }

        if (FindNearestTarget(cast) is not { } nextTarget)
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
        var struckEnemies = toolkit.StrikeReachable(arrival, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
        impactEffects.AffectStruck(struckEnemies, cast);
        if (!isLastJump)
        {
            return;
        }

        toolkit.Effects.ShowExplosion(arrival, cast.Profile.Radius, SpellToolkit.GetPalette(cast));
        Rejoin(cast, sequence);
    }

    private void Rejoin(SkillCast cast, FlickerSequence sequence)
    {
        sequence.IsOver = true;
        Finish(cast, sequence.Position);
        var ghost = sequence.Ghost;
        if (!GodotObject.IsInstanceValid(ghost))
        {
            cast.Caster.EndVanish(sequence.VanishId);
            return;
        }

        ghost.Rejoin(cast.Caster, RejoinSeconds, () =>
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

        impactEffects.Erupt(position, cast);
    }

    private Enemy? FindNearestTarget(SkillCast cast)
    {
        var caster = cast.Caster;
        return toolkit.FindNearest(caster.GlobalPosition, cast.Profile.Skill.TargetRange)
            .Where(enemy => enemy.IsAlive && caster.Camera.CanSee(enemy.GlobalPosition))
            .FirstOrDefault(enemy => toolkit.CanReach(caster.GlobalPosition, enemy));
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
