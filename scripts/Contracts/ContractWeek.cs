using System.Globalization;

namespace ArpgBase.Contracts;

public static class ContractWeek
{
    public static int FindCurrentKey() => FindKey(DateTime.UtcNow);

    public static int FindKey(DateTime moment)
    {
        return ISOWeek.GetYear(moment) * 100 + ISOWeek.GetWeekOfYear(moment);
    }

    public static TimeSpan FindTimeUntilNextWeek(DateTime moment)
    {
        var daysSinceMonday = ((int)moment.DayOfWeek + 6) % 7;
        var nextMonday = moment.Date.AddDays(7 - daysSinceMonday);
        return nextMonday - moment;
    }
}
