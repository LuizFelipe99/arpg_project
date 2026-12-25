namespace ArpgBase.Actions;

public abstract record MarketAction : GameAction;

public sealed record ListOnMarket(Guid ItemId, long Price) : MarketAction;

public sealed record BuyFromMarket(Guid ListingId, long ExpectedPrice) : MarketAction;

public sealed record WithdrawFromMarket(Guid ListingId) : MarketAction;

public sealed record CollectMarketSales : MarketAction;
