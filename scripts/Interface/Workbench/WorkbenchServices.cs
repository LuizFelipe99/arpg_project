using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Interface.Workbench;

public sealed record WorkbenchServices(
    Character Character,
    GameCatalog Catalog,
    AccountWallet Wallet,
    IActionRunner Actions,
    ItemForge ItemForge,
    EssenceCrafter EssenceCrafter,
    CurrencyApplier CurrencyApplier,
    ItemTooltip Tooltip);
