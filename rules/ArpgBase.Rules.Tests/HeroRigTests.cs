using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Players.Motions;
using Godot;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class HeroRigTests
{
    private const float Tolerance = 0.01f;

    private static readonly GameCatalog Catalog = new();

    private static readonly IReadOnlyList<HeroView> EveryView =
        [new(0), new(1), new(2), new(3), new(4), new(1, true), new(2, true), new(3, true)];

    private static IEnumerable<SkinDefinition> RiggedSkins => Catalog.Skins.Where(skin => skin.ArmsTexturePath is not null);

    [Fact]
    public void EveryAnimatedSkinHasShouldersInEveryFrame()
    {
        Assert.All(Catalog.Skins.Where(skin => skin.IsAnimated), skin =>
        {
            var rig = Catalog.FindHeroRig(skin.Id);
            Assert.NotNull(rig);
            Assert.NotNull(skin.ArmsTexturePath);
            Assert.NotNull(skin.PortraitTexturePath);
            Assert.Equal(HeroView.Count, rig.Idle.Count);
            Assert.Equal(HeroView.Count, rig.Walk.Count);
            Assert.All(rig.Idle, frames => Assert.Equal(skin.IdleFrameCount, frames.Count));
            Assert.All(rig.Walk, frames => Assert.Equal(skin.WalkFrameCount, frames.Count));
        });
    }

    [Fact]
    public void EveryWeaponHasAGrip()
    {
        Assert.All(
            Catalog.Items.Where(item => item.Slot == EquipmentSlot.Weapon),
            weapon => Assert.NotNull(Catalog.HeroGrips.FindGrip(weapon.IconPath)));
        Assert.All(Catalog.HeroGrips.Grips, grip => Assert.NotNull(Catalog.HeroGrips.GetHold(grip)));
    }

    [Fact]
    public void TheHandReachesTheGripWhileWalking()
    {
        foreach (var skin in RiggedSkins)
        {
            var rig = Catalog.FindHeroRig(skin.Id)!;
            foreach (var hold in Catalog.HeroGrips.Holds)
            {
                AssertReachesInEveryFrame(rig, hold, skin.WalkFrameCount);
            }
        }
    }

    [Fact]
    public void HeavyWeaponsPointUpInEveryViewWhileResting()
    {
        var hold = Catalog.HeroGrips.Holds.Single(entry => entry.IsTwoHanded);
        var shoulders = new HeroShoulders(new Vector2(-20f, 0f), new Vector2(20f, 0f));

        Assert.All(EveryView, view =>
            Assert.True(Mathf.Sin(hold.Rest(shoulders, view, 0f).Angle) < -0.2f, $"{view}"));
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(1f, 1f)]
    [InlineData(-1f, 1f)]
    [InlineData(0f, -1f)]
    [InlineData(1f, -1f)]
    [InlineData(-1f, -1f)]
    public void TheWeaponStaysInTheSameHandInEveryDirection(float x, float y)
    {
        var facing = new HeroFacing();
        facing.Face(new Vector2(x, y));
        var rightHandSide = -y * (facing.IsFlipped ? -1f : 1f);

        Assert.All(RiggedSkins, skin =>
        {
            var shoulders = Catalog.FindHeroRig(skin.Id)!.GetShoulders(facing.View, false, 0);
            Assert.True((shoulders.Main.X - shoulders.Off.X) * rightHandSide > 0f, skin.Id);
            foreach (var hold in Catalog.HeroGrips.Holds.Where(hold => hold is { IsOffHanded: false, Id: not "Empty" }))
            {
                var pose = hold.Rest(shoulders, facing.View, 0f);
                Assert.True(Mathf.Cos(pose.Angle) * rightHandSide > 0f, $"{skin.Id} {hold.Id}");
            }
        });
    }

    [Fact]
    public void ALeaningArcherReachesTheBowOnTheMirroredSide()
    {
        Assert.All(RiggedSkins.Where(skin => skin.WeaponFolder.EndsWith("ranger_weapons")), skin =>
        {
            var rig = Catalog.FindHeroRig(skin.Id)!;
            foreach (var view in EveryView.Where(view => view.IsMirrored))
            {
                var shoulders = rig.GetShoulders(view, false, 0);
                var forward = new Vector2(view.Side, view.Front).Angle();
                var bow = Catalog.HeroGrips.GetBowStance(view).Aim(shoulders, new HeroAim(forward, 0f, 0f, 0f)).Hand;
                var leaned = HeroBowStance.LeanTowardsBow(shoulders, bow, rig.ArmLength, 1f);
                Assert.True(leaned.Off.DistanceTo(bow) <= rig.ArmLength, $"{skin.Id} {view}");
                Assert.Equal(shoulders.Main, leaned.Main);
                Assert.Equal(shoulders, HeroBowStance.LeanTowardsBow(shoulders, bow, rig.ArmLength, 0f));
            }
        });
    }

    [Theory]
    [InlineData(-90f)]
    [InlineData(-29f)]
    [InlineData(0f)]
    [InlineData(89f)]
    public void TheArmFollowsOnlyPartOfTheSwing(float offsetDegrees)
    {
        var hold = Catalog.HeroGrips.Holds.Single(entry => entry.Id == "Blade");
        var shoulders = new HeroShoulders(Vector2.Zero, Vector2.Zero);
        var offset = Mathf.DegToRad(offsetDegrees);

        var pose = hold.Aim(shoulders, new HeroView(2), new HeroAim(0f, offset, 0f, 0f), 48f);

        Assert.Equal(offset, pose.Angle, Tolerance);
        Assert.True(Mathf.Abs(pose.Hand.Angle()) <= Mathf.Abs(offset) * 0.5f + Tolerance);
        Assert.True(pose.Hand.Length() <= 48f);
    }

    [Fact]
    public void ARaisedWeaponLiftsTheWholeArm()
    {
        var hold = Catalog.HeroGrips.Holds.Single(entry => entry.Id == "Blade");
        var shoulders = new HeroShoulders(Vector2.Zero, Vector2.Zero);

        var pose = hold.Aim(shoulders, new HeroView(0), new HeroAim(Mathf.Pi / 2f, Mathf.Pi, 0f, 1f), 48f);

        Assert.True(pose.Hand.Y < -30f);
    }

    [Theory]
    [InlineData("Staff")]
    [InlineData("Wand")]
    public void CastersNeverPointTheWeaponAtTheGround(string holdId)
    {
        var hold = Catalog.HeroGrips.Holds.Single(entry => entry.Id == holdId);
        var shoulders = new HeroShoulders(new Vector2(-20f, 0f), new Vector2(20f, 0f));
        foreach (var view in EveryView)
        {
            var aimAngle = Mathf.Pi / 2f - view.Index * Mathf.Pi / 4f;
            foreach (var swing in new[] { -34f, 0f, 26f })
            {
                var aim = new HeroAim(aimAngle, Mathf.DegToRad(swing), 0f, 0f);
                var pose = hold.Aim(shoulders, view, aim, 48f);
                Assert.True(Mathf.Sin(pose.Angle) < -0.3f, $"{view} giro {swing}");
            }
        }
    }

    [Fact]
    public void EveryBowHasAStringThatCanBePulled()
    {
        var bows = Catalog.HeroGrips.Grips.Where(grip => Catalog.HeroGrips.GetHold(grip).IsOffHanded).ToList();

        Assert.NotEmpty(bows);
        Assert.All(bows, bow =>
        {
            Assert.NotNull(bow.String);
            Assert.True(bow.String.FindMiddle(bow, false).X < bow.X);
            Assert.Equal(bow.X, bow.String.FindMiddle(bow, true).X);
        });
    }

    [Fact]
    public void EveryBowMotionPullsAndReleasesTheString()
    {
        var bowMotions = Catalog.HeroMotions.Motions.Where(motion => motion.Id.StartsWith("bow_")).ToList();

        Assert.NotEmpty(bowMotions);
        Assert.All(bowMotions, motion =>
        {
            var pulled = motion.Keys.ToList().FindIndex(key => key is { Draw: >= 1f, Hold: 1f });
            Assert.True(pulled >= 0, motion.Id);
            Assert.Contains(motion.Keys.Skip(pulled), key => key.Hold == 0f);
        });
    }

    [Fact]
    public void EveryViewHasItsOwnBowStance()
    {
        Assert.Equal(Enumerable.Range(0, HeroView.Count), Catalog.HeroGrips.BowStances.Select(stance => stance.View).Order());
    }

    [Fact]
    public void TheBowIsALineOnlyFromTheFrontAndFromBehind()
    {
        Assert.Equal([0, 4], Catalog.HeroGrips.BowStances.Where(stance => stance.IsEdgeOn).Select(stance => stance.View).Order());
    }

    [Fact]
    public void TheArrowIsPerpendicularToTheBow()
    {
        Assert.All(BowPoses().Where(entry => entry is { Turn: 0f, Stance.IsEdgeOn: false }), entry =>
        {
            var arrow = (entry.Pose.Hand - entry.Stance.FindPullPoint(entry.Shoulders)).Angle();
            var difference = Mathf.RadToDeg(Mathf.AngleDifference(arrow, entry.Pose.Angle));
            Assert.True(Mathf.Abs(difference) < 5f, $"vista {entry.Stance.View}: {difference}");
        });
    }

    [Fact]
    public void ThePullingElbowNeverRisesAboveTheShoulder()
    {
        Assert.All(BowPoses(), entry =>
        {
            var shoulder = entry.Stance.TurnShoulders(entry.Shoulders, 1f).Main;
            foreach (var draw in new[] { 0.25f, 0.5f, 0.75f, 1f, 1.35f })
            {
                var hand = entry.Stance.FindNock(entry.Pose.Hand, entry.Shoulders, draw);
                var elbow = HeroArmBend.Reach(shoulder, hand, entry.ArmLength / 2f, entry.Stance.PullElbow).Elbow;
                Assert.True(elbow.Y >= shoulder.Y, $"vista {entry.Stance.View} giro {entry.Turn} puxão {draw}");
            }
        });
    }

    [Fact]
    public void BothHandsReachTheBowInEveryStance()
    {
        Assert.All(BowPoses(), entry =>
        {
            var turned = entry.Stance.TurnShoulders(entry.Shoulders, 1f);
            var pull = entry.Stance.FindPullPoint(entry.Shoulders);
            Assert.True(turned.Off.DistanceTo(entry.Pose.Hand) <= entry.ArmLength, $"arco na vista {entry.Stance.View}");
            Assert.True(turned.Main.DistanceTo(pull) <= entry.ArmLength, $"corda na vista {entry.Stance.View}");
            Assert.True(entry.Pose.Hand.DistanceTo(pull) > 28f, $"puxão curto na vista {entry.Stance.View}");
        });
    }

    [Fact]
    public void ThePullingHandStaysBelowTheFace()
    {
        Assert.All(BowPoses(), entry =>
        {
            var highest = Mathf.Min(entry.Shoulders.Main.Y, entry.Shoulders.Off.Y) - 14f;
            Assert.True(entry.Stance.FindPullPoint(entry.Shoulders).Y >= highest, $"vista {entry.Stance.View}");
        });
    }

    [Fact]
    public void ThePullingElbowNeverJumps()
    {
        const int steps = 40;
        Assert.All(BowPoses(), entry =>
        {
            var shoulder = entry.Stance.TurnShoulders(entry.Shoulders, 1f).Main;
            var pull = entry.Stance.FindPullPoint(entry.Shoulders);
            var elbows = Enumerable.Range(0, steps + 1)
                .Select(step => entry.Pose.Hand.Lerp(pull, (float)step / steps))
                .Select(hand => HeroArmBend.Reach(shoulder, hand, entry.ArmLength / 2f, entry.Stance.PullElbow).Elbow)
                .ToList();
            Assert.All(elbows.Zip(elbows.Skip(1)), pair =>
                Assert.True(pair.First.DistanceTo(pair.Second) < 6f, $"vista {entry.Stance.View}"));
        });
    }

    [Fact]
    public void OnlyTheFrontDiagonalHidesTheFarShoulder()
    {
        var views = Enumerable.Range(0, HeroView.Count).Select(index => new HeroView(index));

        Assert.Equal([1], views.Where(view => view.HasFarShoulderBehind).Select(view => view.Index));
    }

    [Theory]
    [InlineData(0f, 1f, 0, false)]
    [InlineData(1f, 1f, 1, false)]
    [InlineData(1f, 0f, 2, false)]
    [InlineData(1f, -1f, 3, false)]
    [InlineData(0f, -1f, 4, false)]
    [InlineData(-1f, -1f, 3, true)]
    [InlineData(-1f, 0f, 2, true)]
    [InlineData(-1f, 1f, 1, true)]
    public void TheHeroFacesEightDirections(float x, float y, int viewIndex, bool isFlipped)
    {
        var facing = new HeroFacing();
        var direction = new Vector2(x, y).Normalized();

        facing.Face(direction);

        Assert.Equal(viewIndex, facing.View.Index);
        Assert.Equal(isFlipped, facing.IsFlipped);
        Assert.True(facing.Direction.Dot(direction) > 1f - Tolerance);
    }

    [Fact]
    public void ASmallTurnNearTheEdgeKeepsTheSameView()
    {
        var facing = new HeroFacing();
        facing.Face(Vector2.Right);

        facing.Face(Vector2.FromAngle(Mathf.DegToRad(25f)));

        Assert.Equal(2, facing.View.Index);
        facing.Face(Vector2.FromAngle(Mathf.DegToRad(35f)));
        Assert.Equal(1, facing.View.Index);
    }

    [Fact]
    public void TheArmKeepsItsLengthAndStopsAtFullStretch()
    {
        var near = HeroArmBend.Reach(Vector2.Zero, new Vector2(20f, 10f), 24f, 1f);
        var far = HeroArmBend.Reach(Vector2.Zero, new Vector2(200f, 0f), 24f, 1f);

        Assert.Equal(new Vector2(20f, 10f), near.Hand);
        Assert.Equal(24f, near.Elbow.Length(), Tolerance);
        Assert.Equal(24f, near.Elbow.DistanceTo(near.Hand), Tolerance);
        Assert.True(far.Hand.X < 48f);
    }

    private static IEnumerable<BowPose> BowPoses()
    {
        return
            from skin in RiggedSkins
            where skin.WeaponFolder.EndsWith("ranger_weapons")
            let rig = Catalog.FindHeroRig(skin.Id)!
            from stance in Catalog.HeroGrips.BowStances
            let view = new HeroView(stance.View)
            let shoulders = rig.GetShoulders(view, false, 0)
            from turn in new[] { -30f, 0f, 30f }
            let forward = new Vector2(view.Side, view.Front).Angle()
            let pose = stance.Aim(shoulders, new HeroAim(forward, Mathf.DegToRad(turn), 0f, 0f))
            select new BowPose(stance, shoulders, pose, turn, rig.ArmLength);
    }

    private sealed record BowPose(HeroBowStance Stance, HeroShoulders Shoulders, HeroHandPose Pose, float Turn, float ArmLength);

    private static void AssertReachesInEveryFrame(HeroRig rig, HeroHold hold, int frameCount)
    {
        foreach (var view in EveryView)
        {
            for (var frameIndex = 0; frameIndex < frameCount; frameIndex++)
            {
                var swing = Mathf.Cos(Mathf.Tau * frameIndex / frameCount);
                var shoulders = rig.GetShoulders(view, true, frameIndex);
                var pose = hold.Rest(shoulders, view, swing);
                var isReachable = hold.FindShoulder(shoulders).DistanceTo(pose.Hand) <= rig.ArmLength + 1f;
                Assert.True(isReachable, $"{rig.SkinId} {hold.Id} {view} quadro {frameIndex}");
            }
        }
    }
}
