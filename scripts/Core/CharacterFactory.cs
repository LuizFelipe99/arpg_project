using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Core;

public sealed class CharacterFactory(GameCatalog catalog, Random random)
{
    private const int StartingItemLevel = 1;

    public CharacterSave Create(string name, CharacterClass characterClass)
    {
        var weapon = new LootGenerator(catalog, random).Create(
            catalog.GetItem(characterClass.StartingItemId), catalog.Rarities[0], StartingItemLevel);
        return new CharacterSave
        {
            Name = name,
            ClassId = characterClass.Id,
            Equipment = CreateStartingEquipment(characterClass, weapon)
        };
    }

    private Dictionary<EquipmentSlot, ItemInstance> CreateStartingEquipment(CharacterClass characterClass, ItemInstance weapon)
    {
        var equipment = new Dictionary<EquipmentSlot, ItemInstance> { [EquipmentSlot.Weapon] = weapon };
        if (characterClass.StartingShieldId is not { } shieldId)
        {
            return equipment;
        }

        equipment[EquipmentSlot.Shield] = new LootGenerator(catalog, random).Create(
            catalog.GetItem(shieldId), catalog.Rarities[0], StartingItemLevel);
        return equipment;
    }
}
