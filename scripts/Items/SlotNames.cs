namespace ArpgBase.Items;

public static class SlotNames
{
    private static readonly Dictionary<EquipmentSlot, string> PluralNames = new()
    {
        [EquipmentSlot.Weapon] = "armas",
        [EquipmentSlot.Shield] = "escudos",
        [EquipmentSlot.Helmet] = "elmos",
        [EquipmentSlot.Armor] = "armaduras",
        [EquipmentSlot.Pants] = "calças",
        [EquipmentSlot.Boots] = "botas",
        [EquipmentSlot.Amulet] = "amuletos",
        [EquipmentSlot.Ring] = "anéis",
        [EquipmentSlot.Belt] = "cintos"
    };

    public static string DescribePlural(EquipmentSlot slot) => PluralNames.GetValueOrDefault(slot, slot.ToString());
}
