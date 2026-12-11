using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class LegacyItemUpgrader(GameCatalog catalog)
{
    public ItemInstance Upgrade(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        if (definition is not { Slot: EquipmentSlot.Weapon, ClassId: { } classId })
        {
            return item;
        }

        var speedStat = catalog.GetClassOrDefault(classId).SpeedStat;
        if (speedStat == StatType.AttackSpeed || item.Stats.All(roll => roll.Stat != StatType.AttackSpeed))
        {
            return item;
        }

        var upgradedStats = item.Stats
            .Select(roll => roll.Stat == StatType.AttackSpeed ? roll with { Stat = speedStat } : roll)
            .ToList();
        return item with { Stats = upgradedStats };
    }
}
