namespace ArpgBase.Online;

public sealed record Expedition(int Id, string ZoneId, string DifficultyId, int Seed)
{
    private const string PlacePrefix = "map:";

    public static string DescribePlace(int expeditionId) => PlacePrefix + expeditionId;
}
