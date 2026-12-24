namespace ArpgBase.Interface;

public static class MarketTexts
{
    public static string DescribeTimeLeft(DateTimeOffset expiresAt)
    {
        var timeLeft = expiresAt - DateTimeOffset.UtcNow;
        if (timeLeft <= TimeSpan.Zero)
        {
            return "prazo encerrado";
        }

        return timeLeft.TotalHours >= 1d
            ? $"faltam {timeLeft.Days}d {timeLeft.Hours}h"
            : "falta menos de 1h";
    }
}
