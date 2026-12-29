using System.Text;
using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Skills;

namespace ArpgBase.Interface;

public sealed class SkillDescriber(GameCatalog catalog, Character character)
{
    private const string MutedColor = InterfacePalette.MutedHex;
    private const string HighlightColor = "ffd966";
    private const string WarningColor = "ff7a6b";
    private const string NextRankColor = "86d98f";

    private static readonly Dictionary<SkillModifier, (string Label, string Format)> ModifierFormats = new()
    {
        [SkillModifier.Damage] = (Localizable("de dano"), "P0"),
        [SkillModifier.CriticalChance] = (Localizable("de chance crítica"), "P0"),
        [SkillModifier.CriticalDamage] = (Localizable("de dano crítico"), "P0"),
        [SkillModifier.Radius] = (Localizable("de área"), "P0"),
        [SkillModifier.Cooldown] = (Localizable("de tempo de recarga"), "P0"),
        [SkillModifier.ManaCost] = (Localizable("de custo de mana"), "P0"),
        [SkillModifier.Duration] = (Localizable("de duração"), "P0"),
        [SkillModifier.EffectPower] = (Localizable("de efeito do elemento"), "P0"),
        [SkillModifier.FreezeSeconds] = (Localizable("s de imobilização"), "0.0#"),
        [SkillModifier.Healing] = (Localizable("da vida máxima recuperada por acerto"), "P1"),
        [SkillModifier.Execution] = (Localizable("no limite de vida para executar inimigos comuns"), "P0"),
        [SkillModifier.FinalBlast] = (Localizable("acertos somados à explosão final"), "0.#")
    };

    private static readonly Dictionary<SkillKind, string> CountLabels = new()
    {
        [SkillKind.ExplosiveProjectile] = Localizable("projétil|projéteis"),
        [SkillKind.PiercingProjectile] = Localizable("projétil|projéteis"),
        [SkillKind.Chain] = Localizable("alvo|alvos"),
        [SkillKind.Smite] = Localizable("alvo|alvos"),
        [SkillKind.Rain] = Localizable("impacto|impactos"),
        [SkillKind.Flicker] = Localizable("salto|saltos"),
        [SkillKind.Summon] = Localizable("esqueleto|esqueletos")
    };

    private static readonly Dictionary<SkillTransformation, (string CountLabel, string PowerLabel)> PathLabels = new()
    {
        [SkillTransformation.Cluster] = (Localizable("brasa|brasas"), Localizable("do dano em cada brasa")),
        [SkillTransformation.Ricochet] = (Localizable("salto|saltos"), Localizable("do dano em cada salto")),
        [SkillTransformation.ScorchedGround] = (Localizable("pulso de fogo no chão|pulsos de fogo no chão"), Localizable("do dano por pulso")),
        [SkillTransformation.HuntingSparks] = (Localizable("disparo por pulso|disparos por pulso"), Localizable("do dano por disparo")),
        [SkillTransformation.BouncingImpact] = (Localizable("quique|quiques"), Localizable("do dano por quique")),
        [SkillTransformation.BurstingTargets] = ("", Localizable("do dano em cada estouro")),
        [SkillTransformation.Split] = (Localizable("estilhaço|estilhaços"), Localizable("do dano por estilhaço")),
        [SkillTransformation.Returning] = ("", Localizable("do dano na volta")),
        [SkillTransformation.Fork] = (Localizable("alvo|alvos"), ""),
        [SkillTransformation.SingleTarget] = (Localizable("golpe extra|golpes extras"), Localizable("do dano por golpe extra")),
        [SkillTransformation.Echo] = (Localizable("onda|ondas"), Localizable("do dano por onda extra")),
        [SkillTransformation.RadialShards] = (Localizable("projétil|projéteis"), Localizable("do dano por projétil")),
        [SkillTransformation.ChainingTargets] = (Localizable("salto|saltos"), Localizable("do dano por salto")),
        [SkillTransformation.Slowing] = ("", Localizable("de lentidão")),
        [SkillTransformation.Ward] = ("", Localizable("de dano recebido a menos")),
        [SkillTransformation.Pulling] = ("", Localizable("de força de atração")),
        [SkillTransformation.Colossal] = ("", Localizable("da soma dos impactos em um só")),
        [SkillTransformation.Swift] = ("", Localizable("de velocidade de ataque dos esqueletos")),
        [SkillTransformation.Exploding] = ("", Localizable("do dano na explosão de cada esqueleto")),
        [SkillTransformation.Stunning] = ("", Localizable("s de atordoamento")),
        [SkillTransformation.Cursing] = ("", Localizable("de dano recebido a mais pelos inimigos")),
        [SkillTransformation.Perpetual] = ("", Localizable("de dano extra enquanto mantida"))
    };

    private static readonly Dictionary<SkillTransformation, string> PathPowerFormats = new()
    {
        [SkillTransformation.Stunning] = "0.0#"
    };

    private readonly DamageEstimator _estimator = new(catalog, character);

    public string DescribeAttack()
    {
        var element = catalog.GetElement(character.AttackElement);
        var description = new StringBuilder();
        AppendHeading(description, Localize("Ataque básico"), element, Localize("Sem custo de mana"));
        AppendEstimate(description, _estimator.EstimateAttack(), element);
        var stats = character.Stats;
        var rate = SpeedTexts.DescribeRate(stats.SpeedStat).ToLowerInvariant();
        description.Append($"\n[color=#{MutedColor}]{stats.AttacksPerSecond:0.00} {rate}[/color]");
        return description.ToString();
    }

    public string DescribeSkill(SkillDefinition skill)
    {
        var element = catalog.GetElement(skill.Element);
        var rank = character.Skills.Book.GetRank(skill.Id);
        var profile = character.Skills.CreateProfile(skill);
        var description = new StringBuilder();
        AppendHeading(description, skill.Name, element, DescribeSkillRank(skill, rank));
        description.Append($"\n{skill.Description}");
        description.Append($"\n[color=#{MutedColor}]{SkillTagNames.Describe(skill)}[/color]");
        if (skill.ArmorDamageRatio > 0f)
        {
            description.Append(Localize($"\n[color=#{HighlightColor}]+{skill.ArmorDamageRatio:P0} da armadura somada ao dano[/color]"));
        }

        if (skill.TauntSeconds > 0f)
        {
            description.Append(Localize($"\n[color=#{HighlightColor}]Provoca por {skill.TauntSeconds:0.#} s[/color]"));
        }

        foreach (var path in character.Skills.Augments.FindActivePaths(skill))
        {
            description.Append($"\n[color=#{NextRankColor}]{path.Name}: {path.Description}[/color]");
        }

        AppendSquads(description, profile);
        description.Append('\n');
        AppendEstimate(description, _estimator.EstimateSkill(profile), element);
        description.Append($"\n[color=#{MutedColor}]{DescribeCosts(profile)}[/color]");
        description.Append($"\n[color=#{MutedColor}]{DescribePace(skill)}[/color]");
        if (rank is > 0 and < SkillBook.MaximumRank)
        {
            var nextEstimate = _estimator.EstimateSkill(character.Skills.CreateProfile(skill, 1));
            description.Append(Localize($"\n[color=#{NextRankColor}]Próximo nível: DPS {nextEstimate.DamagePerSecond:N0}[/color]"));
        }

        return description.ToString();
    }

    private static void AppendSquads(StringBuilder text, SkillProfile profile)
    {
        if (profile.Squads.Count == 0)
        {
            return;
        }

        var squadTexts = profile.Squads.Select(squad => $"{squad.Definition.Name}: {squad.Count}");
        text.Append($"\n[color=#{HighlightColor}]{string.Join("  •  ", squadTexts)}[/color]");
    }

    public string DescribePassive(PassiveDefinition passive)
    {
        var rank = character.Skills.Book.GetRank(passive.Id);
        var description = new StringBuilder();
        description.Append($"[font_size=17]{passive.Name}[/font_size]\n");
        description.Append(Localize($"[color=#{MutedColor}]Passiva  •  {DescribeRank(rank, passive.MaximumRank)}[/color]\n"));
        description.Append(passive.Description);
        foreach (var effect in passive.Effects)
        {
            description.Append($"\n[color=#{HighlightColor}]{DescribeEffect(effect, Math.Max(1, rank))}[/color]");
        }

        if (rank == 0 || rank >= passive.MaximumRank)
        {
            return description.ToString();
        }

        var nextEffects = passive.Effects.Select(effect => DescribeEffect(effect, rank + 1));
        description.Append(Localize($"\n[color=#{NextRankColor}]Próximo nível:\n{string.Join("\n", nextEffects)}[/color]"));
        return description.ToString();
    }

    public string DescribeRequirement(SkillTreeNode node)
    {
        var skills = character.Skills;
        if (skills.IsUnlocked(node))
        {
            return DescribeRankLimit(skills.Book.GetRank(node.Id), skills.Book.GetMaximumRank(node.Id));
        }

        if (skills.Access.DescribeLock(skills.FindTree(node)) is { } lockText)
        {
            return Warn(lockText);
        }

        var requirements = new List<string>();
        if (character.Level < node.RequiredLevel)
        {
            requirements.Add(Localize($"nível {node.RequiredLevel}"));
        }

        if (node.RequiredNodeId is { } requiredNodeId && !skills.IsLearned(requiredNodeId))
        {
            requirements.Add(GetNodeName(requiredNodeId));
        }

        return Warn(Localize($"Exige {string.Join(Localize(" e "), requirements)}"));
    }

    public string DescribeAugment(AugmentDefinition augment)
    {
        var skill = catalog.GetSkill(augment.SkillId);
        var augments = character.Skills.Augments;
        var rank = augments.GetRank(augment);
        var transformation = augments.GetPath(augment).Transformation!.Value;
        var isPath = augment.Transformation is not null;
        var effectLines = augment.Effects
            .Select(effect => DescribeModifier(effect, skill, transformation, isPath));
        return $"[font_size=17]{augment.Name}[/font_size]  {rank}/{augments.GetTier(augment).MaximumRank}"
            + $"\n{DescribePurpose(augment)}"
            + $"\n[color=#{HighlightColor}]{string.Join("\n", effectLines)}[/color]"
            + DescribeAugmentLevels(augment)
            + DescribeAugmentRequirement(augment);
    }

    private string DescribeAugmentLevels(AugmentDefinition augment)
    {
        var requiredLevels = character.Skills.Augments.GetTier(augment).RequiredLevels
            .Select(requiredLevel =>
                $"[color=#{(character.Level >= requiredLevel ? NextRankColor : WarningColor)}]{requiredLevel}[/color]");
        return Localize($"\n[color=#{MutedColor}]Libera no nível[/color] {string.Join(" • ", requiredLevels)}");
    }

    private string DescribeAugmentRequirement(AugmentDefinition augment)
    {
        var augments = character.Skills.Augments;
        var requirement = augments.IsUnlocked(augment)
            ? string.Empty
            : Warn(Localize($"Exige 1 ponto em {augments.FindPrevious(augment).Name}"));
        return augment.Transformation is null ? requirement : DescribePathLimit(augment) + requirement;
    }

    private string DescribePathLimit(AugmentDefinition augment)
    {
        var augments = character.Skills.Augments;
        var activeCount = augments.FindActivePaths(catalog.GetSkill(augment.SkillId)).Count;
        var summary = Localize($"\n[color=#{MutedColor}]Caminhos ativos nesta magia: {activeCount}/{TransformationRules.MaximumActivePaths}[/color]");
        if (!augments.IsPathBlocked(augment))
        {
            return summary;
        }

        return augments.FindConflictingPath(augment) is { } conflictingPath
            ? summary + Warn(Localize($"Não combina com {conflictingPath.Name}. Reinicie a magia para trocar."))
            : summary + Warn(Localize("Limite de caminhos atingido. Reinicie a magia para trocar."));
    }

    private static string DescribePurpose(AugmentDefinition augment)
    {
        return augment.Transformation is null ? $"[color=#{MutedColor}]{Localize("Por ponto:")}[/color]" : augment.Description;
    }

    private static string Warn(string message) => $"\n[color=#{WarningColor}]{message}[/color]";

    private string DescribeRankLimit(int rank, int maximumRank)
    {
        return rank < maximumRank && rank >= SkillBook.GetRankLimit(character.Level)
            ? Warn(Localize($"O nível {rank + 1} exige personagem nível {SkillBook.GetLevelForRank(rank + 1)}"))
            : string.Empty;
    }

    private string DescribeSkillRank(SkillDefinition skill, int rank)
    {
        var bonusRank = character.Skills.GetBonusRank(skill);
        return bonusRank > 0 ? Localize($"Nível {rank} (+{bonusRank})/{SkillBook.MaximumRank}") : DescribeRank(rank);
    }

    private static string DescribeRank(int rank, int maximumRank = SkillBook.MaximumRank)
    {
        return rank == 0 ? Localize("Não aprendida (valores do nível 1)") : Localize($"Nível {rank}/{maximumRank}");
    }

    private static string DescribeModifier(
        AugmentEffect effect,
        SkillDefinition skill,
        SkillTransformation transformation,
        bool isPath)
    {
        var (label, format) = effect.Modifier switch
        {
            SkillModifier.Count => (CountLabels[skill.Kind], "0"),
            SkillModifier.TransformationCount => (FindPathLabels(transformation).CountLabel, "0"),
            SkillModifier.TransformationPower =>
                (FindPathLabels(transformation).PowerLabel, PathPowerFormats.GetValueOrDefault(transformation, "P0")),
            _ => ModifierFormats[effect.Modifier]
        };
        var isPathValue = isPath
            && effect.Modifier is (SkillModifier.TransformationCount or SkillModifier.TransformationPower);
        var sign = effect.ValuePerRank < 0f || isPathValue ? string.Empty : "+";
        return $"{sign}{effect.ValuePerRank.ToString(format)} {ChooseForm(label, effect.ValuePerRank)}";
    }

    private static (string CountLabel, string PowerLabel) FindPathLabels(SkillTransformation transformation)
    {
        return PathLabels.GetValueOrDefault(transformation, (string.Empty, string.Empty));
    }

    private static string ChooseForm(string label, float amount)
    {
        var forms = Localize(label).Split('|');
        return amount > 1f ? forms[^1] : forms[0];
    }

    private void AppendHeading(StringBuilder text, string name, ElementDefinition element, string detail)
    {
        text.Append($"[font_size=17][color=#{character.GetPalette(element.Element).Main.ToHtml(false)}]{name}[/color][/font_size]\n");
        text.Append($"[color=#{MutedColor}]{element.Name}  •  {detail}[/color]");
    }

    private static void AppendEstimate(StringBuilder text, DamageEstimate estimate, ElementDefinition element)
    {
        text.Append(Localize($"\n[color=#{HighlightColor}][font_size=20]DPS {estimate.DamagePerSecond:N0}[/font_size][/color]"));
        text.Append($" [color=#{MutedColor}]{Localize("em 1 alvo")}[/color]");
        if (estimate.MaximumDamagePerSecond > estimate.DamagePerSecond)
        {
            text.Append(Localize($"\nAté {estimate.MaximumDamagePerSecond:N0} se todos os projéteis acertarem"));
        }

        text.Append(Localize($"\nDano por acerto: {estimate.MinimumHit:N0} a {estimate.MaximumHit:N0}"));
        text.Append(Localize($"\nCrítico: {estimate.CriticalChance:P0} de chance, dano x{estimate.CriticalMultiplier:0.00}"));
        if (estimate.HitCount > 1)
        {
            text.Append(Localize($"\nAcertos por uso: {estimate.HitCount}"));
        }

        if (estimate.PeriodicDamagePerSecond > 0f)
        {
            text.Append(Localize($"\n{element.EffectName}: {estimate.PeriodicDamagePerSecond:N0}/s (já no DPS)"));
        }
    }

    private static string DescribePace(SkillDefinition skill)
    {
        var speedStat = skill.UsesAttackSpeed ? StatType.AttackSpeed : StatType.CastSpeed;
        var speedName = StatFormatter.GetLabel(speedStat).ToLowerInvariant();
        return skill.IsQuick
            ? Localize($"Rápida: a {speedName} reduz a recarga")
            : Localize($"Poderosa: a {speedName} e a redução de recarga encurtam a espera");
    }

    private static string DescribeSpending(SkillProfile profile)
    {
        var skill = profile.Skill;
        if (skill.ConsumesResource)
        {
            return Localize($"Exige {skill.ResourceCost:0} de Fúria e gasta toda; +{skill.DamagePerResourceSpent:P1} de dano por ponto");
        }

        if (skill.ResourceCost > 0f)
        {
            return Localize($"Fúria {skill.ResourceCost:0}");
        }

        if (skill.ResourceGain > 0f || skill.ResourceOnCast > 0f)
        {
            return skill.ResourceOnCast > 0f ? Localize($"Gera {skill.ResourceOnCast:0} de Fúria") : Localize($"Gera {skill.ResourceGain:0} de Fúria por inimigo atingido");
        }

        return Localize($"Mana {profile.ManaCost:0.#} ({profile.ManaCost / profile.Cooldown:0.#}/s)");
    }

    private static string DescribeCosts(SkillProfile profile)
    {
        if (profile.IsSustained)
        {
            return Localize($"Ligar e desligar  •  Mana {profile.SustainManaPerSecond:0.#}/s enquanto ligada  •  Sem recarga");
        }

        var details = new List<string> { DescribeSpending(profile), Localize($"Recarga {profile.Cooldown:0.0#} s") };
        if (profile.Duration > 0f)
        {
            details.Add(profile.HasEternalMinions
                ? Localize("Dura até morrer")
                : Localize($"Dura {profile.Duration:0.#} s"));
        }

        if (profile.Skill.WardFraction > 0f)
        {
            details.Add(Localize($"-{profile.WardFraction:P0} de dano recebido"));
        }

        if (profile.FreezeSeconds > 0f)
        {
            details.Add($"{(profile.Skill.Element == Element.Physical ? Localize("Atordoa") : Localize("Congela"))} {profile.FreezeSeconds:0.##} s");
        }

        return string.Join(" • ", details);
    }

    private string DescribeEffect(PassiveEffect effect, int rank)
    {
        var value = effect.CalculateValue(rank);
        return effect.Kind switch
        {
            PassiveEffectKind.ElementDamage => Localize($"+{value:P1} de dano de {catalog.GetElement(effect.Element!.Value).Name}"),
            PassiveEffectKind.EffectPower => Localize($"+{value:P0} de {catalog.GetElement(effect.Element!.Value).EffectName}"),
            PassiveEffectKind.Combustion => Localize($"Explosão com {value:P0} do seu dano"),
            PassiveEffectKind.CombustionChance => Localize($"{value:P0} de chance de explodir"),
            PassiveEffectKind.EternalMinions => Localize("Invocações sem limite de tempo"),
            PassiveEffectKind.Shatter => Localize($"+{value:P0} de dano contra eles"),
            _ => StatFormatter.Describe(new StatRoll(effect.Stat!.Value, value))
        };
    }

    private string GetNodeName(string nodeId)
    {
        return catalog.FindSkill(nodeId)?.Name ?? catalog.GetPassive(nodeId).Name;
    }
}
