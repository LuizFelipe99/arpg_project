using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Interface;

public sealed record MarketServices(
    Character Character,
    GameCatalog Catalog,
    AccountWallet Wallet,
    IActionRunner Actions,
    OnlineMarket Market);
