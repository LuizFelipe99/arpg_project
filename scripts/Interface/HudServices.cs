using ArpgBase.Items;
using ArpgBase.Online;
using ArpgBase.Persistence;

namespace ArpgBase.Interface;

public sealed record HudServices(
    ItemForge ItemForge,
    EssenceCrafter EssenceCrafter,
    AccountStash Stash,
    AccountCurrencyStash CurrencyStash,
    AccountWallet Wallet,
    Merchant Merchant,
    GameRoom Room,
    Action SaveCharacter);
