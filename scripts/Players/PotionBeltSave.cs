namespace ArpgBase.Players;

public sealed record PotionBeltSave(
    IReadOnlyList<string?> SlotIds,
    IReadOnlyList<string> OwnedEffectIds,
    IReadOnlyDictionary<string, int> Charges);
