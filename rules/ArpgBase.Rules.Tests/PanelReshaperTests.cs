using ArpgBase.Interface;
using Godot;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class PanelReshaperTests
{
    private const float HeaderHeight = 20f;

    private static readonly Vector2 Area = new(1600f, 900f);
    private static readonly Rect2 Panel = new(100f, 200f, 300f, 190f);

    [Theory]
    [InlineData(102f, 300f, PanelGrip.Left)]
    [InlineData(398f, 300f, PanelGrip.Right)]
    [InlineData(250f, 202f, PanelGrip.Top)]
    [InlineData(398f, 388f, PanelGrip.Right | PanelGrip.Bottom)]
    [InlineData(250f, 215f, PanelGrip.Move)]
    [InlineData(250f, 300f, PanelGrip.None)]
    [InlineData(50f, 300f, PanelGrip.None)]
    public void EachPartOfThePanelHasItsGrip(float x, float y, PanelGrip expected)
    {
        Assert.Equal(expected, PanelReshaper.FindGrip(Panel, new Vector2(x, y), HeaderHeight));
    }

    [Theory]
    [InlineData(PanelGrip.Move)]
    [InlineData(PanelGrip.Left | PanelGrip.Top)]
    [InlineData(PanelGrip.Right | PanelGrip.Bottom)]
    public void ThePanelNeverLeavesTheScreenOrGetsTooSmall(PanelGrip grip)
    {
        foreach (var motion in new Vector2[] { new(-5000f, -5000f), new(5000f, 5000f), new(37f, -12f) })
        {
            var panel = PanelReshaper.Reshape(Panel, motion, grip, ChatPlacement.MinimumSize, Area);

            Assert.True(panel.Position.X >= 0f && panel.Position.Y >= 0f);
            Assert.True(panel.End.X <= Area.X && panel.End.Y <= Area.Y);
            Assert.True(panel.Size.X >= ChatPlacement.MinimumSize.X && panel.Size.Y >= ChatPlacement.MinimumSize.Y);
        }
    }

    [Fact]
    public void PullingTheLeftEdgeKeepsTheRightEdgeInPlace()
    {
        var panel = PanelReshaper.Reshape(Panel, new Vector2(-40f, 90f), PanelGrip.Left, ChatPlacement.MinimumSize, Area);

        Assert.Equal(new Rect2(60f, 200f, 340f, 190f), panel);
    }

    [Fact]
    public void AChatOnTheRightStaysOnTheRightInAnotherResolution()
    {
        var corner = new Rect2(Area - Panel.Size, Panel.Size);
        var smallArea = new Vector2(1280f, 720f);

        var panel = ChatPlacement.Create(corner, Area).Place(smallArea);

        Assert.Equal(new Rect2(smallArea - Panel.Size, Panel.Size), panel);
    }
}
