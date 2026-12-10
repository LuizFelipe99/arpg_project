using ArpgBase.Items;
using ArpgBase.Online;
using ArpgBase.Persistence;

namespace ArpgBase.Interface;

public sealed record HudServices(ItemForge ItemForge, AccountStash Stash, GameRoom Room);
