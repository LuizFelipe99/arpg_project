using ArpgBase.Items;

namespace ArpgBase.World;

public sealed record LootSpecialty(IReadOnlyList<EquipmentSlot> Slots, float WeightMultiplier);
