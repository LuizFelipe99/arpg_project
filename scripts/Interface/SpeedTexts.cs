using ArpgBase.Items;

namespace ArpgBase.Interface;

public static class SpeedTexts
{
    public static string DescribeRate(StatType speedStat)
    {
        return speedStat == StatType.CastSpeed ? Localize("Conjurações por segundo") : Localize("Ataques por segundo");
    }

    public static string DescribeShortRate(StatType speedStat)
    {
        return speedStat == StatType.CastSpeed ? Localize("Conjurações/s") : Localize("Ataques/s");
    }
}
