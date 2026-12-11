namespace ArpgBase.Online;

public readonly record struct HordeAuthority(int ExpeditionId, int AuthorityId, int PreviousId, bool IsPreviousLive)
{
    public const int Leader = 1;

    public static HordeAuthority None => new(0, 0, 0, false);

    public static int Elect(bool isLeaderInMap, int currentAuthorityId, IReadOnlyCollection<int> membersInMap)
    {
        if (isLeaderInMap)
        {
            return Leader;
        }

        return membersInMap.Contains(currentAuthorityId) ? currentAuthorityId : membersInMap.DefaultIfEmpty(0).Min();
    }
}
