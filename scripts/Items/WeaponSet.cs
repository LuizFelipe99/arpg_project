namespace ArpgBase.Items;

public static class WeaponSet
{
    public const int Count = 2;

    public static readonly EquipmentSlot[] Slots = [EquipmentSlot.Weapon, EquipmentSlot.Shield];

    public static int Normalize(int setIndex) => Math.Clamp(setIndex, 0, Count - 1);

    public static int Other(int setIndex) => (Normalize(setIndex) + 1) % Count;
}
