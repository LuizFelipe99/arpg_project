using ArpgBase.Core;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class ExperienceGapTests
{
    private const int EnemyLevel = 34;

    private static readonly GameCatalog Catalog = new();

    [Theory]
    [InlineData(20, 1f)]
    [InlineData(34, 1f)]
    [InlineData(37, 1f)]
    [InlineData(38, 0.94f)]
    [InlineData(45, 0.52f)]
    [InlineData(100, 0.3f)]
    public void ExperienceFallsSlowlyAboveTheMapLevel(int characterLevel, float expectedRatio)
    {
        Assert.Equal(expectedRatio, Catalog.ExperienceGap.CalculateRatio(characterLevel, EnemyLevel), 3);
    }
}
