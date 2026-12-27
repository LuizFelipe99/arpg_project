using System.Net;
using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace Arpg.Api.Tests;

public sealed class MarketTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const long StartingGold = 5000L;
    private const long Price = 300L;
    private const string TraderName = "Jogador";

    private static readonly GameCatalog Catalog = new();

    [Fact]
    public async Task TheMarketNeedsASession()
    {
        var client = fixture.Application.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/market")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/market/own")).StatusCode);
    }

    [Fact]
    public async Task ASaleCrossesTwoAccounts()
    {
        var seller = await EnterAsync("Vendedora");
        var buyer = await EnterAsync("Compradora");
        var item = await seller.EarnItemAsync();
        await seller.ListAsync(item, Price);
        Assert.Empty(seller.Inventory);
        var offer = await FindOfferAsync(buyer, item.Id);
        Assert.Equal("Vendedora", offer.SellerName);
        Assert.Equal(ItemFingerprint.Create(item), ItemFingerprint.Create(offer.Item));
        Assert.False(offer.IsOwn);
        Assert.True((await FindOfferAsync(seller, item.Id)).IsOwn);

        Assert.True((await buyer.RunAsync(new BuyFromMarket(offer.Id, Price))).IsCompleted);
        Assert.True((await seller.RunAsync(new CollectMarketSales())).IsCompleted);

        await buyer.ReloadAsync();
        await seller.ReloadAsync();
        Assert.Equal(item.Id, Assert.Single(buyer.Inventory).Id);
        Assert.Equal(StartingGold - Price, buyer.Gold);
        Assert.Empty(seller.Inventory);
        Assert.Equal(StartingGold + Price, seller.Gold);
        Assert.Empty(await seller.ListOwnAsync());
    }

    [Fact]
    public async Task SimultaneousBuyersGetASingleItem()
    {
        var seller = await EnterAsync("Vende");
        var buyers = await Task.WhenAll(Enumerable.Range(0, 6).Select(index => EnterAsync($"Compra {index}")));
        for (var round = 0; round < 5; round++)
        {
            var listingId = await seller.ListAsync(await seller.EarnItemAsync(), Price);

            var outcomes = await Task.WhenAll(
                buyers.Select(buyer => buyer.RunAsync(new BuyFromMarket(listingId, Price))));

            Assert.Single(outcomes, outcome => outcome.IsCompleted);
        }

        Assert.Equal(5, buyers.Sum(buyer => buyer.Inventory.Count));
        Assert.Equal(6 * StartingGold - 5 * Price, buyers.Sum(buyer => buyer.Gold));
    }

    [Fact]
    public async Task WithdrawingWhileSomeoneBuysHasOneWinner()
    {
        var seller = await EnterAsync("Vende");
        var buyer = await EnterAsync("Compra");
        for (var round = 0; round < 8; round++)
        {
            var item = await seller.EarnItemAsync();
            var listingId = await seller.ListAsync(item, 10L);

            var outcomes = await Task.WhenAll(
                seller.RunAsync(new WithdrawFromMarket(listingId)),
                buyer.RunAsync(new BuyFromMarket(listingId, 10L)));

            Assert.Single(outcomes, outcome => outcome.IsCompleted);
            Assert.Single(seller.Inventory.Concat(buyer.Inventory), owned => owned.Id == item.Id);
        }
    }

    [Fact]
    public async Task RepeatedRequestsAreAppliedOnce()
    {
        var seller = await EnterAsync("Vende");
        var buyer = await EnterAsync("Compra");
        var item = await seller.EarnItemAsync();
        var listing = seller.PrepareRequest(new ListOnMarket(item.Id, Price));
        await Task.WhenAll(seller.SendRawAsync(listing), seller.SendRawAsync(listing));
        await seller.ReloadAsync();
        var listingId = Assert.Single(await seller.ListOwnAsync()).Id;

        var purchase = buyer.PrepareRequest(new BuyFromMarket(listingId, Price));
        await Task.WhenAll(buyer.SendRawAsync(purchase), buyer.SendRawAsync(purchase));
        var collection = seller.PrepareRequest(new CollectMarketSales());
        await Task.WhenAll(seller.SendRawAsync(collection), seller.SendRawAsync(collection));

        await buyer.ReloadAsync();
        await seller.ReloadAsync();
        Assert.Equal(item.Id, Assert.Single(buyer.Inventory).Id);
        Assert.Equal(StartingGold - Price, buyer.Gold);
        Assert.Equal(StartingGold + Price, seller.Gold);
    }

    [Fact]
    public async Task ASaveWithTheListedItemIsRefused()
    {
        var seller = await EnterAsync("Vende");
        var item = await seller.EarnItemAsync();
        await seller.ListAsync(item, Price);

        seller.AddToInventory(item);
        var refusal = await seller.SendRawAsync(seller.PrepareRequest(new CollectMarketSales()));

        Assert.Equal(ApiFailureKind.Rejected, refusal.Failure!.Kind);
        await seller.ReloadAsync();
        Assert.Empty(seller.Inventory);
        Assert.Single(await seller.ListOwnAsync());
    }

    [Fact]
    public async Task TheDatabaseRefusesASecondListingOfTheSameItem()
    {
        var seller = await EnterAsync("Vende");
        var listingId = await seller.ListAsync(await seller.EarnItemAsync(), Price);
        var copyId = Guid.NewGuid();

        await Assert.ThrowsAsync<PostgresException>(() => fixture.QueryAsync(database =>
            database.Database.ExecuteSqlAsync($"""
                INSERT INTO market_listings
                SELECT {copyId}, account_id, item_id, seller_name, content, slot, rarity_id, item_level, search_text, price,
                    created_at, expires_at, sold_at
                FROM market_listings WHERE id = {listingId}
                """)));
    }

    [Fact]
    public async Task SearchFiltersAndPagesTheListings()
    {
        var seller = await EnterAsync("Loja");
        var visitor = await EnterAsync("Visita");
        var pageSize = Catalog.Market.PageSize;
        var items = new List<ItemInstance>();
        for (var index = 0; index < pageSize + 1; index++)
        {
            items.Add(await seller.EarnItemAsync());
            await seller.ListAsync(items[^1], 1_000_000L + index);
        }

        var firstPage = await SearchAsync(visitor, new MarketSearch(Order: MarketOrder.MostExpensive));
        Assert.Equal(pageSize, firstPage.Offers.Count);
        Assert.True(firstPage.HasNextPage);
        Assert.Equal(items[^1].Id, firstPage.Offers[0].Item.Id);
        var secondPage = await SearchAsync(visitor, new MarketSearch(Order: MarketOrder.MostExpensive, Page: 1));
        Assert.Equal(items[0].Id, secondPage.Offers[0].Item.Id);

        var definition = Catalog.GetItem(items[0].DefinitionId);
        var found = await SearchAsync(visitor, new MarketSearch(
            definition.Name.ToUpperInvariant(), definition.Slot, items[0].RarityId, MarketOrder.MostExpensive));
        Assert.Contains(found.Offers, offer => offer.Item.Id == items[0].Id);
        Assert.All(found.Offers, offer => Assert.Equal(definition.Slot, Catalog.GetItem(offer.Item.DefinitionId).Slot));
        Assert.Empty((await SearchAsync(visitor, new MarketSearch("nada_com_%_este nome"))).Offers);
        Assert.NotNull((await visitor.Board.SearchAsync(new MarketSearch(new string('a', 200)))).Failure);
        Assert.NotNull((await visitor.Board.SearchAsync(new MarketSearch("a\0b"))).Failure);
    }

    [Fact]
    public async Task ACrystalSaleCrossesTwoAccounts()
    {
        const string crystalId = "chaos";
        var seller = await EnterAsync("Vende");
        var buyer = await EnterAsync("Compra");
        await buyer.ReceiveCrystalsAsync(fixture, crystalId, 9);
        var item = await seller.EarnItemAsync();
        Assert.True((await seller.RunAsync(new ListOnMarket(item.Id, 4L, crystalId))).IsCompleted);
        var offer = await FindOfferAsync(buyer, item.Id);
        Assert.Equal(crystalId, offer.CurrencyId);

        Assert.False((await buyer.RunAsync(new BuyFromMarket(offer.Id, 4L))).IsCompleted);
        Assert.True((await buyer.RunAsync(new BuyFromMarket(offer.Id, 4L, crystalId))).IsCompleted);
        Assert.True((await seller.RunAsync(new CollectMarketSales())).IsCompleted);

        await buyer.ReloadAsync();
        await seller.ReloadAsync();
        Assert.Equal(item.Id, Assert.Single(buyer.Inventory).Id);
        Assert.Equal(5, buyer.CountCrystals(crystalId));
        Assert.Equal(4, seller.CountCrystals(crystalId));
        Assert.Equal(StartingGold, buyer.Gold);
        Assert.Equal(StartingGold, seller.Gold);
        Assert.Empty(await seller.ListOwnAsync());
    }

    [Fact]
    public async Task EveryFilterKeepsTheMatchingListing()
    {
        var seller = await EnterAsync("Filtros");
        var visitor = await EnterAsync("Visita");
        var item = await seller.EarnItemAsync();
        await seller.RunAsync(new ListOnMarket(item.Id, 777L, "chaos"));
        var definition = Catalog.GetItem(item.DefinitionId);
        var roll = item.Stats[0];
        var minimum = (decimal)roll.Value;
        var search = new MarketSearch
        {
            BaseIds = [item.DefinitionId],
            Affixes = [new AffixRequirement(roll.Stat, minimum)],
            CurrencyId = "chaos",
            ClassId = definition.ClassId,
            MinimumLevel = item.ItemLevel,
            MaximumLevel = item.ItemLevel,
            MinimumPrice = 777L,
            MaximumPrice = 777L,
            MinimumSockets = item.SocketCount,
            Budget = new Dictionary<string, long> { ["chaos"] = 777L }
        };
        MarketSearch[] misses =
        [
            search with { Affixes = [new AffixRequirement(roll.Stat, minimum + 1m)] },
            search with { BaseIds = [Catalog.Items.First(other => other.Slot != definition.Slot).Id] },
            search with { CurrencyId = MarketRules.GoldId },
            search with { CurrencyId = null },
            search with { MinimumLevel = item.ItemLevel + 1 },
            search with { MaximumLevel = item.ItemLevel - 1 },
            search with { MinimumPrice = 778L },
            search with { MaximumPrice = 776L },
            search with { MinimumSockets = item.SocketCount + 1 },
            search with { Budget = new Dictionary<string, long> { ["chaos"] = 776L, [MarketRules.GoldId] = 999_999L } }
        ];

        Assert.Equal(item.Id, Assert.Single((await SearchAsync(visitor, search)).Offers).Item.Id);
        foreach (var miss in misses)
        {
            Assert.DoesNotContain((await SearchAsync(visitor, miss)).Offers, offer => offer.Item.Id == item.Id);
        }
    }

    [Theory]
    [InlineData("affix=Inventado:1")]
    [InlineData("affix=Damage:1)%20||%20exists($)")]
    [InlineData("budget=gold")]
    [InlineData("base=a%00b")]
    public async Task BrokenFiltersAreRefused(string query)
    {
        var client = fixture.Application.CreateClient();
        var api = new AccountApi(client);
        var session = await api.RegisterAsync(new Credentials($"f_{Guid.NewGuid():N}"[..16], "senha-de-teste"));
        api.UseToken(session.Content!.Token);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"/market?{query}")).StatusCode);
    }

    [Fact]
    public async Task ParallelTradingNeverCreatesItemsOrGold()
    {
        const int itemsPerPlayer = 3;
        var players = await Task.WhenAll(Enumerable.Range(0, 5).Select(index => EnterAsync($"{TraderName} {index}")));
        var expectedIds = new List<Guid>();
        foreach (var player in players)
        {
            for (var index = 0; index < itemsPerPlayer; index++)
            {
                expectedIds.Add((await player.EarnItemAsync()).Id);
            }
        }

        var completedCounts = await Task.WhenAll(players.Select((player, index) => TradeAtRandomAsync(player, new Random(index))));

        Assert.True(completedCounts.Sum() > 40);
        var listings = new List<OwnListing>();
        foreach (var player in players)
        {
            await player.ReloadAsync();
            listings.AddRange(await player.ListOwnAsync());
        }

        var foundIds = players
            .SelectMany(player => player.Inventory)
            .Concat(listings.Where(listing => !listing.IsSold).Select(listing => listing.Item))
            .Select(item => item.Id);
        Assert.Equal(expectedIds.Order(), foundIds.Order());
        Assert.Equal(
            players.Length * StartingGold,
            players.Sum(player => player.Gold) + listings.Where(listing => listing.IsSold).Sum(listing => listing.Price));
    }

    private static async Task<int> TradeAtRandomAsync(MarketPlayer player, Random random)
    {
        var completedCount = 0;
        for (var step = 0; step < 50; step++)
        {
            var action = await PickActionAsync(player, random);
            completedCount += (await player.RunAsync(action)).IsCompleted ? 1 : 0;
        }

        return completedCount;
    }

    private static async Task<GameAction> PickActionAsync(MarketPlayer player, Random random)
    {
        var choice = random.Next(5);
        if (choice <= 1 && player.Inventory.Count > 0)
        {
            return new ListOnMarket(player.Inventory[random.Next(player.Inventory.Count)].Id, random.Next(1, 400));
        }

        if (choice == 2 && (await player.ListOwnAsync()).FirstOrDefault() is { } ownListing)
        {
            return new WithdrawFromMarket(ownListing.Id);
        }

        if (choice == 3)
        {
            return new CollectMarketSales();
        }

        var offers = (await SearchAsync(player, new MarketSearch(Order: MarketOrder.Cheapest))).Offers
            .Where(offer => offer.SellerName.StartsWith(TraderName, StringComparison.Ordinal))
            .ToList();
        if (offers.Count == 0)
        {
            return new CollectMarketSales();
        }

        var offer = offers[random.Next(offers.Count)];
        return new BuyFromMarket(offer.Id, offer.Price);
    }

    private static async Task<MarketPage> SearchAsync(MarketPlayer player, MarketSearch search)
    {
        var result = await player.Board.SearchAsync(search);
        Assert.True(result.Failure is null, result.Failure?.Message);
        return result.Content!;
    }

    private static async Task<MarketOffer> FindOfferAsync(MarketPlayer player, Guid itemId)
    {
        var page = await SearchAsync(player, new MarketSearch());
        return page.Offers.Single(offer => offer.Item.Id == itemId);
    }

    private Task<MarketPlayer> EnterAsync(string characterName)
    {
        return MarketPlayer.EnterAsync(fixture, characterName, StartingGold);
    }
}
