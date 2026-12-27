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

        for (var viewIndex = 0; viewIndex < HeroView.Count; viewIndex++)
        {
            Assert.True(Mathf.Sin(hold.Rest(shoulders, new HeroView(viewIndex), 0f).Angle) < -0.2f, $"vista {viewIndex}");
        }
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

    [Fact]
    public void OnlyTheFrontDiagonalHidesTheFarShoulder()
    {
        var views = Enumerable.Range(0, HeroView.Count).Select(index => new HeroView(index));

        Assert.Equal([1], views.Where(view => view.HasOffShoulderBehind).Select(view => view.Index));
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

    private static void AssertReachesInEveryFrame(HeroRig rig, HeroHold hold, int frameCount)
    {
        for (var viewIndex = 0; viewIndex < HeroView.Count; viewIndex++)
        {
            var view = new HeroView(viewIndex);
            for (var frameIndex = 0; frameIndex < frameCount; frameIndex++)
            {
                var swing = Mathf.Cos(Mathf.Tau * frameIndex / frameCount);
                var shoulders = rig.GetShoulders(view, true, frameIndex);
                var pose = hold.Rest(shoulders, view, swing);
                var isReachable = shoulders.Main.DistanceTo(pose.Hand) <= rig.ArmLength + 1f;
                Assert.True(isReachable, $"{rig.SkinId} {hold.Id} vista {viewIndex} quadro {frameIndex}");
            }
        }
    }
}
