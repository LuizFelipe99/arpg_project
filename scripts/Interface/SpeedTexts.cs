using ArpgBase.Items;

namespace ArpgBase.Interface;

public static class SpeedTexts
{
    public static string DescribeRate(StatType speedStat)
    {
        return speedStat == StatType.CastSpeed ? "Conjurações por segundo" : "Ataques por segundo";
    }

    public static string DescribeShortRate(StatType speedStat)
    {
        return speedStat == StatType.CastSpeed ? "Conjurações/s" : "Ataques/s";
    }
}
