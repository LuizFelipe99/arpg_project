namespace ArpgBase.Items;

public static class ItemTypeNames
{
    private static readonly Dictionary<EquipmentSlot, string> NamesBySlot = new()
    {
        [EquipmentSlot.Weapon] = "Varinha",
        [EquipmentSlot.Shield] = "Escudo",
        [EquipmentSlot.Helmet] = "Capacete",
        [EquipmentSlot.Armor] = "Armadura",
        [EquipmentSlot.Pants] = "Calça",
        [EquipmentSlot.Boots] = "Botas",
        [EquipmentSlot.Amulet] = "Amuleto",
        [EquipmentSlot.Ring] = "Anel",
        [EquipmentSlot.Belt] = "Cinto"
    };

    public static string Describe(ItemDefinition definition)
    {
        return definition.IsTwoHanded ? "Cajado" : NamesBySlot[definition.Slot];
    }
}
