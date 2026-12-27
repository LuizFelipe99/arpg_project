namespace ArpgBase.Items;

public static class SlotNames
{
    private static readonly Dictionary<EquipmentSlot, string> PluralNames = new()
    {
        [EquipmentSlot.Weapon] = Localizable("armas"),
        [EquipmentSlot.Shield] = Localizable("escudos"),
        [EquipmentSlot.Helmet] = Localizable("elmos"),
        [EquipmentSlot.Armor] = Localizable("armaduras"),
        [EquipmentSlot.Pants] = Localizable("calças"),
        [EquipmentSlot.Boots] = Localizable("botas"),
        [EquipmentSlot.Amulet] = Localizable("amuletos"),
        [EquipmentSlot.Ring] = Localizable("anéis"),
        [EquipmentSlot.Belt] = Localizable("cintos")
    };

    private static readonly Dictionary<EquipmentSlot, string> SingularNames = new()
    {
        [EquipmentSlot.Weapon] = Localizable("Arma"),
        [EquipmentSlot.Shield] = Localizable("Escudo"),
        [EquipmentSlot.Helmet] = Localizable("Elmo"),
        [EquipmentSlot.Armor] = Localizable("Armadura"),
        [EquipmentSlot.Pants] = Localizable("Calça"),
        [EquipmentSlot.Boots] = Localizable("Botas"),
        [EquipmentSlot.Amulet] = Localizable("Amuleto"),
        [EquipmentSlot.Ring] = Localizable("Anel"),
        [EquipmentSlot.Belt] = Localizable("Cinto")
    };

    public static string DescribePlural(EquipmentSlot slot) => Localize(PluralNames.GetValueOrDefault(slot, slot.ToString()));

    public static string DescribeSingular(EquipmentSlot slot) => Localize(SingularNames.GetValueOrDefault(slot, slot.ToString()));
}
