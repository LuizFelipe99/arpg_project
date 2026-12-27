using System.Globalization;

namespace ArpgBase.Items;

public sealed record AffixRequirement(StatType Stat, decimal Minimum = 0m)
{
    private const char Separator = ':';

    public string ToQuery() => $"{Stat}{Separator}{Minimum.ToString(CultureInfo.InvariantCulture)}";

    public static AffixRequirement? Parse(string text)
    {
        var parts = text.Split(Separator);
        if (parts.Length != 2 || !Enum.TryParse<StatType>(parts[0], out var stat) || !Enum.IsDefined(stat))
        {
            return null;
        }

        return decimal.TryParse(parts[1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var minimum)
            ? new AffixRequirement(stat, minimum)
            : null;
    }
}
