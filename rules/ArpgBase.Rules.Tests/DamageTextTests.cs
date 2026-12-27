using System.Globalization;
using ArpgBase.Combat;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class DamageTextTests
{
    [Theory]
    [InlineData(950f, "950")]
    [InlineData(9_999f, "9999")]
    [InlineData(10_000f, "10k")]
    [InlineData(12_560f, "12,5k")]
    [InlineData(250_900f, "250k")]
    [InlineData(999_999f, "999k")]
    [InlineData(1_000_000f, "1M")]
    [InlineData(2_500_000f, "2,5M")]
    [InlineData(3_000_000_000f, "3B")]
    public void BigHitsAreAbbreviated(float amount, string expectedText)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");

        Assert.Equal(expectedText, DamageText.Describe(amount, true));
    }

    [Fact]
    public void FullNumbersStayWhenTheOptionIsOff()
    {
        Assert.Equal("1250000", DamageText.Describe(1_250_000f, false));
    }
}
