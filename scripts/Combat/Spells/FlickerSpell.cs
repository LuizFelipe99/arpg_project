using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class FlickerSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float ArrivalDistance = 26f;
    private const float CloseEnoughDistance = 45f;
    private const float CrossingDistance = 40f;
    private const float CrossingAngle = Mathf.Tau * 0.4f;
    private const float SamePlaceDistance = 8f;
    private const float FlickerSafetySeconds = 1f;
    private const float LandingWardSeconds = 3f;

    public void Cast(SkillCast cast)
    {
        var caster = cast.Caster;
        if (FindNearestTarget(cast) is not { } target)
        {
            var origin = caster.GlobalPosition;
            toolkit.Effects.PlayImpact(origin, cast.Profile.Radius, ImpactStyles.For(cast.Profile.Skill), SpellToolkit.GetPalette(cast));
            toolkit.StrikeReachable(origin, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
            Finish(cast);
            return;
        }

        var tuning = cast.Profile.Skill.Flicker
            ?? throw new InvalidOperationException($"{cast.Profile.Skill.Id} não tem o bloco flicker em skills.json");
        var jumpCount = 1 + cast.Profile.FindCount(SkillTransformation.ChainingTargets);
        var flickerId = caster.BeginFlicker(tuning, jumpCount * tuning.JumpInterval + FlickerSafetySeconds);
        if (!caster.IsEcho)
        {
            var trail = new FlickerTrail();
            trail.Initialize(caster, flickerId, tuning);
            toolkit.AddArea(trail);
        }

        var sequence = new FlickerSequence(target, jumpCount, flickerId, tuning);
        Jump(cast, sequence);
        if (jumpCount > 1)
        {
            toolkit.Repeat(jumpCount - 1, tuning.JumpInterval, () => JumpAgain(cast, sequence));
        }
    }

    private void JumpAgain(SkillCast cast, FlickerSequence sequence)
    {
        if (!cast.Caster.IsInFlicker(sequence.FlickerId))
        {
            return;
        }

        if (!TryKeepTarget(cast, sequence))
        {
            End(cast, sequence);
            return;
        }

        cast.Caster.ShowAttack();
        Jump(cast, sequence);
    }

    private void Jump(SkillCast cast, FlickerSequence sequence)
    {
        sequence.RemainingJumps--;
        var isLastJump = sequence.RemainingJumps == 0;
        var travelSeconds = Math.Min(sequence.Tuning.JumpSeconds, sequence.Tuning.JumpInterval);
        cast.Caster.FlickTo(
            FindArrival(cast.Caster.GlobalPosition, sequence, isLastJump),
            travelSeconds,
            () => Strike(cast, sequence, isLastJump));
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
        sequence.LandingPosition = null;
        return true;
    }

    private Vector2 FindArrival(Vector2 heroPosition, FlickerSequence sequence, bool isLastJump)
    {
        var targetPosition = sequence.Target.GlobalPosition;
        if (heroPosition.DistanceTo(targetPosition) > CloseEnoughDistance)
        {
            var arrival = targetPosition + targetPosition.DirectionTo(heroPosition) * ArrivalDistance;
            sequence.LandingPosition = arrival;
            return arrival;
        }

        var isFirstJumpAtTarget = sequence.LandingPosition is null;
        var landing = sequence.LandingPosition ?? heroPosition;
        sequence.LandingPosition = landing;
        if (!isLastJump)
        {
            return CrossTarget(heroPosition, targetPosition);
        }

        if (isFirstJumpAtTarget)
        {
            return heroPosition;
        }

        return CanReturnTo(landing, heroPosition, targetPosition)
            ? landing
            : CrossTarget(heroPosition, targetPosition);
    }

    private bool CanReturnTo(Vector2 landing, Vector2 heroPosition, Vector2 targetPosition)
    {
        return landing.DistanceTo(heroPosition) > SamePlaceDistance
            && landing.DistanceTo(targetPosition) <= CloseEnoughDistance
            && toolkit.IsPathClear(heroPosition, landing);
    }

    private Vector2 CrossTarget(Vector2 heroPosition, Vector2 targetPosition)
    {
        var side = heroPosition.IsEqualApprox(targetPosition)
            ? Vector2.Left
            : targetPosition.DirectionTo(heroPosition);
        var crossing = targetPosition + side.Rotated(CrossingAngle) * CrossingDistance;
        return toolkit.IsPathClear(heroPosition, crossing) && toolkit.IsPathClear(targetPosition, crossing)
            ? crossing
            : heroPosition;
    }

    private void Strike(SkillCast cast, FlickerSequence sequence, bool isLastJump)
    {
        var position = cast.Caster.GlobalPosition;
        var power = SpellToolkit.CreatePower(cast);
        var struckEnemies = toolkit.StrikeReachable(position, cast.Profile.Radius, cast, power);
        impactEffects.AffectStruck(struckEnemies, cast);
        if (!isLastJump)
        {
            return;
        }

        toolkit.Effects.ShowExplosion(position, cast.Profile.Radius, SpellToolkit.GetPalette(cast));
        End(cast, sequence);
    }

    private void End(SkillCast cast, FlickerSequence sequence)
    {
        cast.Caster.EndFlicker(sequence.Tuning.RecoverySeconds);
        Finish(cast);
    }

    private void Finish(SkillCast cast)
    {
        if (cast.Profile.WardFraction > 0f)
        {
            cast.Caster.Ward(cast.Profile.WardFraction, Math.Max(LandingWardSeconds, cast.Profile.Duration));
        }

        impactEffects.Erupt(cast.Caster.GlobalPosition, cast);
    }

    private Enemy? FindNearestTarget(SkillCast cast)
    {
        var caster = cast.Caster;
        return toolkit.FindNearest(caster.GlobalPosition, cast.Profile.Skill.TargetRange)
            .Where(enemy => enemy.IsAlive && caster.Camera.CanSee(enemy.GlobalPosition))
            .FirstOrDefault(enemy => toolkit.CanReach(caster.GlobalPosition, enemy));
    }

    private sealed class FlickerSequence(Enemy target, int jumpCount, int flickerId, FlickerTuning tuning)
    {
        public int FlickerId { get; } = flickerId;

        public FlickerTuning Tuning { get; } = tuning;

        public Enemy Target { get; set; } = target;

        public Vector2? LandingPosition { get; set; }

        public int RemainingJumps { get; set; } = jumpCount;
    }
}
