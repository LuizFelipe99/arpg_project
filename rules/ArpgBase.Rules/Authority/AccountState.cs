using ArpgBase.Items;
using ArpgBase.Persistence;

namespace ArpgBase.Authority;

public sealed record AccountState(Guid AccountId, IReadOnlyDictionary<Guid, CharacterSave> Characters)
{
    public StashSave? Stash { get; init; }
    public CurrencyStashSave? Currencies { get; init; }
    public WalletSave Wallet { get; init; } = new(0L);
    public AccountLedger Ledger { get; init; } = new();

    public AccountState WithCharacter(Guid characterId, CharacterSave save)
    {
        return this with { Characters = new Dictionary<Guid, CharacterSave>(Characters) { [characterId] = save } };
    }

    public IEnumerable<ItemInstance?> ListItems()
    {
        return Characters.Values
            .SelectMany(save => save.Inventory.Concat(save.Equipment.Values).Concat(save.ReserveWeaponSet.Values))
            .Concat((Stash?.Tabs ?? []).SelectMany(tab => tab.Items.Values));
    }

    public Dictionary<string, long> CountCurrencies()
    {
        return Characters.Values
            .SelectMany(save => save.Essences.Concat(save.Gems).Concat(save.BossFragments).Concat(save.TormentKeys))
            .Concat(Currencies?.Counts ?? [])
            .GroupBy(entry => entry.Key)
            .ToDictionary(group => group.Key, group => group.Sum(entry => (long)entry.Value));
    }
}
