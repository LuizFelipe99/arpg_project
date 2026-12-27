using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Players.Styles;
using ArpgBase.Skills;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class CombatStyleTests
{
    private const float Tolerance = 0.001f;

    private static readonly GameCatalog Catalog = new();
    private static readonly HitPower PlainHit = new(Element.Physical, 1f);
    private static readonly StrikeTarget NearTarget = new(new object(), 80f, 100f);
    private static readonly StrikeTarget FarTarget = new(new object(), 400f, 100f);

    public static TheoryData<string> ClassIds => new(Catalog.Classes.Select(characterClass => characterClass.Id));

    [Theory]
    [MemberData(nameof(ClassIds))]
    public void EveryClassHasItsOwnStyle(string classId)
    {
        var definition = Catalog.GetCombatStyle(Catalog.GetClassOrDefault(classId));

        Assert.Single(Catalog.CombatStyles, style => style.Kind == definition.Kind);
        Assert.Equal(0f, CombatStyle.Create(definition).Charge);
    }

    [Fact]
    public void VikingGrowsStrongerAndTougherWhenSurrounded()
    {
        var style = CreateStyle("viking");

        style.Observe(new StyleSurroundings(5, 0));

        Assert.True(style.Sharpen(PlainHit, NearTarget).Multiplier > 1f);
        Assert.True(style.DamageTakenMultiplier < 1f);
        style.Observe(new StyleSurroundings(0, 0));
        Assert.Equal(1f, style.DamageTakenMultiplier);
    }

    [Fact]
    public void DuelistBuildsRhythmOnlyOnTheRival()
    {
        var style = CreateStyle("duelist");
        style.RecordStrike(NearTarget);
        style.RecordStrike(NearTarget);
        style.RecordStrike(FarTarget);

        Assert.Equal(2f, style.Charge);
        Assert.True(style.Sharpen(PlainHit, NearTarget).Multiplier > 1f);
        Assert.Equal(1f, style.Sharpen(PlainHit, FarTarget).Multiplier);
    }

    [Fact]
    public void DuelistChoosesTheTougherEnemyAsRival()
    {
        var style = CreateStyle("duelist");
        var boss = new StrikeTarget(new object(), 80f, 5000f);
        style.RecordStrike(NearTarget);
        style.RecordStrike(boss);

        Assert.True(style.Sharpen(PlainHit, boss).Multiplier > 1f);
        Assert.Equal(1f, style.Sharpen(PlainHit, NearTarget).Multiplier);
    }

    [Fact]
    public void DuelistAnswersAParryWithOneCritical()
    {
        var style = CreateStyle("duelist");
        style.RecordBlock();

        Assert.True(style.Sharpen(PlainHit, NearTarget).CriticalChanceBonus >= 1f);
        style.RecordStrike(NearTarget);
        Assert.Equal(0f, style.Sharpen(PlainHit, NearTarget).CriticalChanceBonus);
    }

    [Fact]
    public void GuardianReturnsTheStoredBlowsOnlyWithRetaliation()
    {
        var style = CreateStyle("guardian");
        style.RecordWound(40f);
        var bash = CreateProfile("shield_bash");
        var retaliation = CreateProfile("retaliation");

        Assert.Equal(bash.DamageMultiplier, style.Empower(bash).DamageMultiplier);
        Assert.True(style.Empower(retaliation).DamageMultiplier > retaliation.DamageMultiplier);
        Assert.Equal(0f, style.Charge);
    }

    [Fact]
    public void ElementalistIsRewardedForChangingElements()
    {
        var style = CreateStyle("arcanist");
        var fireball = CreateProfile("fireball");
        var iceLance = CreateProfile("ice_lance");

        Assert.Equal(fireball.DamageMultiplier, style.Empower(fireball).DamageMultiplier);
        Assert.True(style.Empower(iceLance).DamageMultiplier > iceLance.DamageMultiplier);
        Assert.Equal(iceLance.DamageMultiplier, style.Empower(iceLance).DamageMultiplier);
    }

    [Fact]
    public void ReaperIsPaidForStandingClose()
    {
        var style = CreateStyle("reaper");

        Assert.True(style.Sharpen(PlainHit, NearTarget).Multiplier > 1f);
        Assert.True(style.Sharpen(PlainHit, NearTarget).HealingFraction > 0f);
        Assert.True(style.Sharpen(PlainHit, FarTarget).Multiplier < 1f);
        style.RecordKill(FarTarget);
        Assert.Equal(0f, style.Charge);
        style.RecordKill(NearTarget);
        Assert.Equal(1f, style.Charge);
    }

    [Fact]
    public void NecromancerIsShieldedByEachMinion()
    {
        var style = CreateStyle("necromancer");

        style.Observe(new StyleSurroundings(9, 4));

        Assert.Equal(4f, style.Charge);
        Assert.True(style.DamageTakenMultiplier < 1f);
    }

    [Fact]
    public void VolleySpeedsUpWithHitsAndSlowsDownWithoutThem()
    {
        var style = CreateStyle("volley");
        for (var hit = 0; hit < 100; hit++)
        {
            style.RecordStrike(FarTarget);
        }

        Assert.Equal(1f, style.Fraction);
        Assert.True(style.AttackSpeedMultiplier > 1f);
        Pass(style, 6f, false);
        Assert.Equal(1f, style.AttackSpeedMultiplier);
    }

    [Fact]
    public void VenomIsStrongerOnTheMove()
    {
        var style = CreateStyle("venom");
        var arrow = CreateProfile("poison_arrow");

        Pass(style, 2f, true);

        Assert.True(style.Empower(arrow).EffectBonus > arrow.EffectBonus);
        Assert.True(style.MoveSpeedMultiplier > 1f);
        Pass(style, 3f, false);
        Assert.Equal(0f, style.Charge);
    }

    [Fact]
    public void MarksmanSpendsTheAimOnAPowerfulShot()
    {
        var style = CreateStyle("marksman");
        var aimedShot = CreateProfile("aimed_shot");
        var heavyShot = CreateProfile("heavy_shot");
        Pass(style, 2f, false);

        Assert.True(style.Empower(aimedShot).DamageMultiplier > aimedShot.DamageMultiplier);
        Assert.Equal(1f, style.Fraction);
        Assert.True(style.Empower(heavyShot).DamageMultiplier > heavyShot.DamageMultiplier * 1.5f);
        Assert.Equal(0f, style.Charge);
    }

    [Fact]
    public void MarksmanLosesTheAimWhenWalking()
    {
        var style = CreateStyle("marksman");
        Pass(style, 2f, false);
        Pass(style, 1f, true);

        Assert.InRange(style.Charge, 0f, Tolerance);
    }

    private static CombatStyle CreateStyle(string classId)
    {
        return CombatStyle.Create(Catalog.GetCombatStyle(Catalog.GetClassOrDefault(classId)));
    }

    private static SkillProfile CreateProfile(string skillId)
    {
        return SkillProfile.Create(
            Catalog.GetSkill(skillId),
            1,
            new Dictionary<SkillModifier, float>(),
            [],
            new SkillHaste(0f, 0f, 0f, 0f));
    }

    private static void Pass(CombatStyle style, float seconds, bool isMoving)
    {
        const float step = 0.05f;
        for (var elapsed = 0f; elapsed < seconds; elapsed += step)
        {
            style.Advance(new StyleMoment(step, isMoving));
        }
    }
}
