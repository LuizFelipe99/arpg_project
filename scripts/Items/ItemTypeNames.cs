namespace ArpgBase.Items;

public static class ItemTypeNames
{
    private static readonly Dictionary<EquipmentSlot, string> NamesBySlot = new()
    {
        [EquipmentSlot.Weapon] = Localizable("Varinha"),
        [EquipmentSlot.Shield] = Localizable("Escudo"),
        [EquipmentSlot.Helmet] = Localizable("Capacete"),
        [EquipmentSlot.Armor] = Localizable("Armadura"),
        [EquipmentSlot.Pants] = Localizable("Calça"),
        [EquipmentSlot.Boots] = Localizable("Botas"),
        [EquipmentSlot.Amulet] = Localizable("Amuleto"),
        [EquipmentSlot.Ring] = Localizable("Anel"),
        [EquipmentSlot.Belt] = Localizable("Cinto")
    };

    public static string Describe(ItemDefinition definition)
    {
        return definition.IsTwoHanded ? Localize("Cajado") : Localize(NamesBySlot[definition.Slot]);
    }
}
