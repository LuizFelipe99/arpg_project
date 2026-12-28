namespace ArpgBase.Items;

public static class MinionStats
{
    public static bool Includes(StatType stat)
    {
        return stat is StatType.MinionSkeletons
            or StatType.MinionArchers
            or StatType.MinionMages
            or StatType.MinionDamage
            or StatType.MinionAttackSpeed
            or StatType.MinionHealth;
    }
}
