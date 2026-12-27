using ArpgBase.Core;
using ArpgBase.Players.Motions;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class HeroMotionTests
{
    private const float Frame = 1f / 60f;
    private const float FullTurn = 360f;

    private static readonly GameCatalog Catalog = new();

    public static TheoryData<string> MotionIds => [.. Catalog.HeroMotions.Motions.Select(motion => motion.Id)];

    [Fact]
    public void EverySkillHasAMotion()
    {
        Assert.All(Catalog.Skills, skill => Assert.NotNull(Catalog.HeroMotions.FindForSkill(skill)));
        Assert.All(Catalog.HeroMotions.SkillMotions.Keys, skillId => Assert.NotNull(Catalog.FindSkill(skillId)));
    }

    [Fact]
    public void EveryClassHasAnAttackSequence()
    {
        Assert.All(Catalog.Classes, characterClass =>
        {
            Assert.NotNull(Catalog.HeroMotions.GetForAttack(characterClass, 0));
            Assert.NotNull(Catalog.HeroMotions.GetForAttack(characterClass, 7));
        });
    }

    [Theory]
    [MemberData(nameof(MotionIds))]
    public void KeysCoverTheWholeMotionInOrder(string motionId)
    {
        var motion = GetMotion(motionId);

        Assert.True(motion.Seconds > 0f);
        Assert.Equal(0f, motion.Keys[0].At);
        Assert.Equal(1f, motion.Keys[^1].At);
        Assert.All(motion.Keys.Zip(motion.Keys.Skip(1)), pair => Assert.True(pair.First.At < pair.Second.At));
    }

    [Theory]
    [MemberData(nameof(MotionIds))]
    public void MotionEndsWithoutAJump(string motionId)
    {
        var motion = GetMotion(motionId);
        if (motion.IsWhirl)
        {
            Assert.Equal(motion.Keys[0].Pose, motion.Keys[^1].Pose);
            return;
        }

        var lastPose = motion.Keys[^1].Pose;
        Assert.Equal(0f, lastPose.Turn % FullTurn);
        Assert.Equal(0f, lastPose.Roll % FullTurn);
        Assert.Equal(HeroPose.Rest, lastPose with { Turn = 0f, Roll = 0f, Draw = 0f, Hold = 0f });
    }

    [Fact]
    public void WhirlStopsFacingTheAim()
    {
        var playback = new HeroMotionPlayback();
        var whirl = GetMotion("whirl");
        const float aimAngle = 1.2f;
        playback.PlaySkill(whirl, 1f, aimAngle);
        var secondsWhirling = 0f;
        var lastAngle = aimAngle;
        while (playback.WhirlAngle is { } angle && secondsWhirling < 5f)
        {
            lastAngle = angle;
            secondsWhirling += Frame;
            playback.Advance(Frame, aimAngle);
        }

        var step = whirl.TurnsPerSecond * MathF.Tau * Frame;
        Assert.InRange(secondsWhirling, 1f, 1f + 1f / whirl.TurnsPerSecond + Frame * 2f);
        Assert.InRange(aimAngle - lastAngle, -0.001f, step + 0.001f);
    }

    [Fact]
    public void RenewingAWhirlKeepsTheAngle()
    {
        var playback = new HeroMotionPlayback();
        var whirl = GetMotion("whirl");
        playback.PlaySkill(whirl, 3f, 0f);
        for (var step = 0; step < 20; step++)
        {
            playback.Advance(Frame, 0f);
        }

        var angle = playback.WhirlAngle;
        playback.PlaySkill(whirl, 3f, 2f);

        Assert.NotNull(angle);
        Assert.Equal(angle, playback.WhirlAngle);
    }

    [Fact]
    public void AttackDoesNotCutASkillShort()
    {
        var playback = new HeroMotionPlayback();
        playback.PlaySkill(GetMotion("spin_slash"), 0.72f, 0f);
        playback.Advance(0.2f, 0f);
        playback.PlayAttack(GetMotion("slash"), 0.3f);
        playback.Advance(0.1f, 0f);

        Assert.True(playback.Pose.Turn > 0f);
    }

    [Fact]
    public void PoseReturnsToRest()
    {
        var playback = new HeroMotionPlayback();
        playback.PlaySkill(GetMotion("ground_slam"), 0.62f, 0f);
        for (var step = 0; step < 60; step++)
        {
            playback.Advance(Frame, 0f);
        }

        Assert.Equal(HeroPose.Rest, playback.Pose);
    }

    [Fact]
    public void LeapMotionLandsWithTheHero()
    {
        var playback = new HeroMotionPlayback();
        var leap = GetMotion("leap_slam");
        playback.PlaySkill(leap, leap.Seconds, 0f);
        playback.FitLeap(0.9f);

        Assert.Equal(0.9f, playback.SkillSeconds * leap.LeapShare, 3);
    }

    private static HeroMotion GetMotion(string motionId)
    {
        return Catalog.HeroMotions.Motions.Single(motion => motion.Id == motionId);
    }
}
