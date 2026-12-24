using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Interface;

public sealed record StashServices(
    Character Character,
    GameCatalog Catalog,
    AccountStash Stash,
    AccountCurrencyStash CurrencyStash,
    AccountWallet Wallet,
    ItemSearchQuery SearchQuery,
    IActionRunner Actions);
