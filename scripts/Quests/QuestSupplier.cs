using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;

namespace ArpgBase.Quests;

public sealed class QuestSupplier(GameCatalog catalog, Character character, LootGenerator lootGenerator)
{
    public ItemInstance Create(QuestEquipment equipment)
    {
        return lootGenerator.GenerateForSlot(
            equipment.ItemLevel, catalog.GetRarity(equipment.RarityId), FindWeakestSlot(), SuitsCharacter);
    }

    public EquipmentSlot FindWeakestSlot()
    {
        return Enum.GetValues<EquipmentSlot>()
            .Where(slot => catalog.Items.Any(item => item.Slot == slot && !item.IsExclusive && SuitsCharacter(item)))
            .MinBy(MeasurePower);
    }

    private float MeasurePower(EquipmentSlot slot)
    {
        return character.Equipment.TryGetValue(slot, out var item)
            ? StatScaling.CalculatePower(catalog.GetRarity(item.RarityId), item.ItemLevel)
            : 0f;
    }

    private bool SuitsCharacter(ItemDefinition definition)
    {
        if (!character.CanUse(definition))
        {
            return false;
        }

        if (character.EquippedWeapon is not { } weapon)
        {
            return true;
        }

        return definition.Slot switch
        {
            EquipmentSlot.Shield => !weapon.IsTwoHanded,
            EquipmentSlot.Weapon => definition.IsTwoHanded == weapon.IsTwoHanded,
            _ => true
        };
    }
}
