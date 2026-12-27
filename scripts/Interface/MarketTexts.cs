namespace ArpgBase.Interface;

public static class MarketTexts
{
    public static string DescribeTimeLeft(DateTimeOffset expiresAt)
    {
        var timeLeft = expiresAt - DateTimeOffset.UtcNow;
        if (timeLeft <= TimeSpan.Zero)
        {
            return Localize("prazo encerrado");
        }

        return timeLeft.TotalHours >= 1d
            ? Localize($"faltam {timeLeft.Days}d {timeLeft.Hours}h")
            : Localize("falta menos de 1h");
    }
}
