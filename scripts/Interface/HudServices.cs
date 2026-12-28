using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Contracts;
using ArpgBase.Items;
using ArpgBase.Online;
using ArpgBase.Persistence;
using ArpgBase.Rifts;

namespace ArpgBase.Interface;

public sealed record HudServices(
    ItemForge ItemForge,
    EssenceCrafter EssenceCrafter,
    AccountStash Stash,
    AccountCurrencyStash CurrencyStash,
    AccountWallet Wallet,
    Merchant Merchant,
    GameRoom Room,
    RiftPlanner RiftPlanner,
    Action SaveCharacter,
    ContractTracker Contracts,
    HunterShop HunterShop,
    IActionRunner Actions,
    OnlineMarket? Market,
    GlobalChat? GlobalChat);
