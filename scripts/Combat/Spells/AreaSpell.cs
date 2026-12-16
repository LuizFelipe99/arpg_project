using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class AreaSpell(SpellToolkit toolkit) : ISpell
{
    private const float HuntingRange = 460f;
    private const float SeekingRange = 420f;
    private const float PullRangeRatio = 1.5f;
    private const float PullSpeed = 520f;

    private static readonly Vector2 AuraOffset = new(0f, -14f);
    private static readonly Vector2 CompanionOffset = new(0f, -90f);

    public void Cast(SkillCast cast)
    {
        var profile = cast.Profile;
        var area = new SpellArea();
        area.Initialize(new SpellAreaSpec(
            profile.Skill.Kind,
            profile.Radius,
            profile.PulseCount,
            profile.Skill.PulseInterval,
            SpellToolkit.GetPalette(cast),
            profile.Skill.ProjectileSpeed,
            profile.Skill.Element == Element.Physical,
            profile.IsSustained,
            profile.Skill.Visual));
        area.Pulsed += position => Pulse(position, cast);
        area.Finished += position => Finish(position, cast);
        Place(area, cast);
        if (profile.Transformation == SkillTransformation.Ward)
        {
            cast.Caster.Ward(profile.WardFraction, profile.Duration);
        }
    }

    private void Place(SpellArea area, SkillCast cast)
    {
        if (cast.Profile.Transformation == SkillTransformation.Companion)
        {
            area.Follow(cast.Caster, CompanionOffset);
            toolkit.AddArea(area);
            return;
        }

        switch (cast.Profile.Skill.Kind)
        {
            case SkillKind.Aura:
                area.Follow(cast.Caster, AuraOffset);
                break;
            case SkillKind.Orb:
                area.Travel(cast.Origin, SpellToolkit.ClampAim(cast));
                break;
            default:
                area.Position = SpellToolkit.ClampAim(cast);
                break;
        }

        if (cast.Profile.Transformation == SkillTransformation.Seeking)
        {
            area.Seek(position => toolkit.FindNearest(position, SeekingRange).FirstOrDefault()?.Center);
        }

        toolkit.AddArea(area);
    }

    private void Pulse(Vector2 position, SkillCast cast)
    {
        if (cast.Profile.Skill.Element == Element.Lightning)
        {
            foreach (var enemy in toolkit.Horde.FindWithin(position, cast.Profile.Radius))
            {
                toolkit.Effects.ShowBolt(position, enemy.Center, SpellToolkit.GetPalette(cast));
            }
        }

        toolkit.StrikeWithin(position, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
        switch (cast.Profile.Transformation)
        {
            case SkillTransformation.Slowing:
                toolkit.SlowWithin(position, cast);
                return;
            case SkillTransformation.Pulling:
                PullToward(position, cast);
                return;
            case SkillTransformation.HuntingSparks:
                SendSparks(position, cast);
                return;
        }
    }

    private void PullToward(Vector2 position, SkillCast cast)
    {
        if (cast.Caster.IsEcho)
        {
            return;
        }

        foreach (var enemy in toolkit.Horde.FindWithin(position, cast.Profile.Radius * PullRangeRatio))
        {
            enemy.Drag(position, PullSpeed * cast.Profile.TransformationPower);
        }
    }

    private void SendSparks(Vector2 position, SkillCast cast)
    {
        var targets = toolkit.FindNearest(position, HuntingRange)
            .OrderBy(enemy => enemy.Center.DistanceTo(position) <= cast.Profile.Radius)
            .Take(cast.Profile.TransformationCount)
            .ToList();
        var power = SpellToolkit.CreateSecondaryPower(cast);
        foreach (var target in targets)
        {
            if (cast.Profile.Skill.Element == Element.Lightning)
            {
                toolkit.Effects.ShowBolt(position, target.Center, SpellToolkit.GetPalette(cast));
                toolkit.DamageDealer.Strike(target, cast.Caster, position.DirectionTo(target.Center), power);
                continue;
            }

            toolkit.SendBolt(position, target, cast).Arrived += (_, enemy) =>
            {
                if (enemy is not null)
                {
                    toolkit.DamageDealer.Strike(enemy, cast.Caster, position.DirectionTo(enemy.Center), power);
                }
            };
        }
    }

    private void Finish(Vector2 position, SkillCast cast)
    {
        if (cast.Profile.FinalBlast <= 0f)
        {
            return;
        }

        var power = SpellToolkit.CreatePower(cast);
        var blastPower = power with { Multiplier = power.Multiplier * cast.Profile.FinalBlast, SkipsEffect = true };
        toolkit.Explode(position, cast.Profile.Radius, cast, blastPower);
    }
}
