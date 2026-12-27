namespace ArpgBase.Combat;

public static class DamageText
{
    private const double SmallestAbbreviatedAmount = 10_000d;
    private const double SmallestWholeAmount = 100d;
    private const double DecimalScale = 10d;

    private static readonly (double Size, string Suffix)[] Units =
    [
        (1_000_000_000_000d, "T"),
        (1_000_000_000d, "B"),
        (1_000_000d, "M"),
        (1_000d, "k")
    ];

    public static string Describe(float amount, bool isAbbreviated)
    {
        var roundedAmount = Math.Round((double)amount, MidpointRounding.AwayFromZero);
        if (!isAbbreviated || roundedAmount < SmallestAbbreviatedAmount)
        {
            return $"{roundedAmount:0}";
        }

        var (size, suffix) = Units.First(unit => roundedAmount >= unit.Size);
        return $"{Shorten(roundedAmount / size):0.#}{suffix}";
    }

    private static double Shorten(double amount)
    {
        return amount >= SmallestWholeAmount
            ? Math.Floor(amount)
            : Math.Floor(amount * DecimalScale) / DecimalScale;
    }
}
