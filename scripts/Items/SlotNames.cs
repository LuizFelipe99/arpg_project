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

    private static readonly Dictionary<EquipmentSlot, string> SingularNames = new()
    {
        [EquipmentSlot.Weapon] = "Arma",
        [EquipmentSlot.Shield] = "Escudo",
        [EquipmentSlot.Helmet] = "Elmo",
        [EquipmentSlot.Armor] = "Armadura",
        [EquipmentSlot.Pants] = "Calça",
        [EquipmentSlot.Boots] = "Botas",
        [EquipmentSlot.Amulet] = "Amuleto",
        [EquipmentSlot.Ring] = "Anel",
        [EquipmentSlot.Belt] = "Cinto"
    };

    public static string DescribePlural(EquipmentSlot slot) => PluralNames.GetValueOrDefault(slot, slot.ToString());

    public static string DescribeSingular(EquipmentSlot slot) => SingularNames.GetValueOrDefault(slot, slot.ToString());
}
