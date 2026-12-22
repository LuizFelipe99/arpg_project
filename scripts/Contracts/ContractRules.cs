using ArpgBase.Items;

namespace ArpgBase.Contracts;

public enum ContractKind
{
    RiftWithoutDeath,
    OpenStrongboxes,
    RiftBossInTime,
    LairOnDifficulty,
    KillElites,
    CompleteMechanics
}

public enum HunterOfferKind
{
    Essence,
    Crate,
    TormentKey
}

public readonly record struct HunterChoice(EquipmentSlot Slot, string BossId);

public sealed record ContractTemplate(
    string Id,
    ContractKind Kind,
    int Marks,
    IReadOnlyList<int> Amounts,
    IReadOnlyList<string> Options);

public sealed record HunterOffer(string Id, HunterOfferKind Kind, int Price, int Amount, string? EssenceId = null);

public sealed record ContractRules(
    int ContractsPerWeek,
    IReadOnlyList<ContractTemplate> Templates,
    IReadOnlyList<HunterOffer> Offers);
