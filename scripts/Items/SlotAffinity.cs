namespace ArpgBase.Items;

public sealed record SlotAffinity(
    EquipmentSlot Slot,
    string Name,
    string Description,
    IReadOnlyList<StatType> SignatureStats)
{
    public bool Includes(StatType stat) => SignatureStats.Contains(stat);
}

public sealed record SlotAffinityRules(int MinimumAffixCount, IReadOnlyList<SlotAffinity> Slots)
{
    public SlotAffinity Get(EquipmentSlot slot) => Slots.First(affinity => affinity.Slot == slot);

    public bool Guarantees(RarityDefinition rarity) => rarity.AffixCount >= MinimumAffixCount;
}
