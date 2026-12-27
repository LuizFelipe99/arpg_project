using System.Text.Json;
using ArpgBase.Actions;
using ArpgBase.Authority;
using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class MarketTests
{
    private const long StartingGold = 10_000L;
    private const long Price = 700L;

    private static readonly GameCatalog Catalog = new();
    private static readonly SaveLimits Limits = SaveLimits.Load();
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private readonly SaveGate _gate = new(Catalog, Limits);
    private readonly AccountAuthority _authority = new(Catalog, Limits);
    private readonly MemoryMarketBoard _market = new();
    private readonly LootGenerator _lootGenerator = new(Catalog, new Random(5));

    [Fact]
    public async Task ASaleMovesTheItemAndTheGoldOnce()
    {
        var seller = await CreateAccountAsync(1);
        var buyer = await CreateAccountAsync(0);
        var item = Hero(seller).Inventory[0];
        seller = await CompleteAsync(seller, new ListOnMarket(item.Id, Price));
        var listing = Assert.Single(_market.Listings);
        Assert.Empty(Hero(seller).Inventory);

        var purchase = await RunAsync(buyer, new BuyFromMarket(listing.Id, Price));
        Assert.True(purchase.Outcome.IsCompleted);
        Assert.Equal(-Price, purchase.Change!.Gold);
        Assert.Equal(item.Id, Assert.Single(purchase.Change.AddedItems).Id);
        buyer = purchase.State;
        Assert.Equal(ItemFingerprint.Create(item), ItemFingerprint.Create(Assert.Single(Hero(buyer).Inventory)));
        Assert.Equal(StartingGold - Price, buyer.Wallet.Gold);

        await AssertRefusedAsync(buyer, new BuyFromMarket(listing.Id, Price));
        await AssertRefusedAsync(seller, new WithdrawFromMarket(listing.Id));
        seller = await CompleteAsync(seller, new CollectMarketSales());
        Assert.Equal(StartingGold + Price, seller.Wallet.Gold);
        await AssertRefusedAsync(seller, new CollectMarketSales());
        Assert.Empty(_market.Listings);
    }

    [Fact]
    public async Task AListedItemCannotComeBackInTheSave()
    {
        var before = await CreateAccountAsync(1);
        var item = Hero(before).Inventory[0];
        var seller = await CompleteAsync(before, new ListOnMarket(item.Id, Price));

        Assert.NotNull(Review(seller, Hero(before)).Problem);
        await AssertRefusedAsync(seller, new ListOnMarket(item.Id, Price));
        await AssertRefusedAsync(seller, new SellItems([item.Id]));
        await AssertRefusedAsync(seller, new DropItem(item.Id));
    }

    [Fact]
    public async Task AWithdrawnItemReturnsOnce()
    {
        var seller = await CreateAccountAsync(1);
        var item = Hero(seller).Inventory[0];
        seller = await CompleteAsync(seller, new ListOnMarket(item.Id, Price));
        var listingId = Assert.Single(_market.Listings).Id;
        await AssertRefusedAsync(await CreateAccountAsync(0), new WithdrawFromMarket(listingId));

        seller = await CompleteAsync(seller, new WithdrawFromMarket(listingId));

        Assert.Equal(item.Id, Assert.Single(Hero(seller).Inventory).Id);
        await AssertRefusedAsync(seller, new WithdrawFromMarket(listingId));
        await AssertRefusedAsync(await CreateAccountAsync(0), new BuyFromMarket(listingId, Price));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-5L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public async Task ImpossiblePricesAreRefused(long price)
    {
        var seller = await CreateAccountAsync(1);

        await AssertRefusedAsync(seller, new ListOnMarket(Hero(seller).Inventory[0].Id, price));
        Assert.Empty(_market.Listings);
    }

    [Fact]
    public async Task LockedEquippedAndForeignItemsCannotBeListed()
    {
        var seller = await CreateAccountAsync(1);
        var item = Hero(seller).Inventory[0];
        var locked = seller.WithCharacter(Hero(seller).Id, Hero(seller) with { LockedItemIds = [item.Id] });
        var slot = Catalog.GetItem(item.DefinitionId).Slot;
        var equipped = seller.WithCharacter(
            Hero(seller).Id,
            Hero(seller) with { Inventory = [], Equipment = new Dictionary<EquipmentSlot, ItemInstance> { [slot] = item } });

        await AssertRefusedAsync(locked, new ListOnMarket(item.Id, Price));
        await AssertRefusedAsync(equipped, new ListOnMarket(item.Id, Price));
        await AssertRefusedAsync(await CreateAccountAsync(1), new ListOnMarket(item.Id, Price));
        Assert.Empty(_market.Listings);
    }

    [Fact]
    public async Task ImpossiblePurchasesChangeNothing()
    {
        var seller = await CreateAccountAsync(1);
        seller = await CompleteAsync(seller, new ListOnMarket(Hero(seller).Inventory[0].Id, Price));
        var listing = Assert.Single(_market.Listings);
        var buyer = await CreateAccountAsync(0);
        var poorBuyer = buyer with { Wallet = new WalletSave(Price - 1L) };
        var fullBuyer = await CreateAccountAsync(Character.InventoryCapacity);
        var sameItemOwner = Give(buyer, [listing.Item]);

        await AssertRefusedAsync(seller, new BuyFromMarket(listing.Id, Price));
        await AssertRefusedAsync(buyer, new BuyFromMarket(listing.Id, 1L));
        await AssertRefusedAsync(poorBuyer, new BuyFromMarket(listing.Id, Price));
        await AssertRefusedAsync(fullBuyer, new BuyFromMarket(listing.Id, Price));
        await AssertRefusedAsync(sameItemOwner, new BuyFromMarket(listing.Id, Price));
        await AssertRefusedAsync(buyer, new BuyFromMarket(Guid.NewGuid(), Price));
        Assert.False(Assert.Single(_market.Listings).IsSold);
    }

    [Fact]
    public async Task AnExpiredListingOnlyReturnsToItsOwner()
    {
        var seller = await CreateAccountAsync(1);
        seller = await CompleteAsync(seller, new ListOnMarket(Hero(seller).Inventory[0].Id, Price));
        var listing = Assert.Single(_market.Listings);
        var buyer = await CreateAccountAsync(0);

        var purchase = await RunAsync(buyer, new BuyFromMarket(listing.Id, Price), listing.ExpiresAt);
        var withdrawal = await RunAsync(seller, new WithdrawFromMarket(listing.Id), listing.ExpiresAt);

        Assert.False(purchase.Outcome.IsCompleted);
        Assert.True(withdrawal.Outcome.IsCompleted);
    }

    [Fact]
    public async Task TheAccountHasAListingLimit()
    {
        var seller = await CreateAccountAsync(Catalog.Market.MaximumListings + 1);
        foreach (var item in Hero(seller).Inventory.Take(Catalog.Market.MaximumListings).ToList())
        {
            seller = await CompleteAsync(seller, new ListOnMarket(item.Id, Price));
        }

        await AssertRefusedAsync(seller, new ListOnMarket(Assert.Single(Hero(seller).Inventory).Id, Price));
    }

    [Fact]
    public async Task RandomTradingNeverCreatesItemsOrGold()
    {
        var accounts = new List<AccountState>();
        for (var accountIndex = 0; accountIndex < 4; accountIndex++)
        {
            accounts.Add(await CreateAccountAsync(6));
        }

        var expectedIds = accounts.SelectMany(ListItemIds).Order().ToList();
        var expectedGold = accounts.Sum(account => account.Wallet.Gold);
        var random = new Random(11);
        var completedCount = 0;
        for (var step = 0; step < 3000; step++)
        {
            var accountIndex = random.Next(accounts.Count);
            var result = await RunAsync(accounts[accountIndex], PickAction(accounts, accountIndex, random));
            completedCount += result.Outcome.IsCompleted ? 1 : 0;
            accounts[accountIndex] = result.State;
            Assert.Null(Review(result.State, Hero(result.State)).Problem);
            var unsold = _market.Listings.Where(listing => !listing.IsSold).Select(listing => listing.Item.Id);
            Assert.Equal(expectedIds, accounts.SelectMany(ListItemIds).Concat(unsold).Order());
            var uncollectedGold = _market.Listings.Where(listing => listing.IsSold).Sum(listing => listing.Price);
            Assert.Equal(expectedGold, accounts.Sum(account => account.Wallet.Gold) + uncollectedGold);
        }

        Assert.True(completedCount > 500);
    }

    private MarketAction PickAction(List<AccountState> accounts, int accountIndex, Random random)
    {
        var items = accounts.SelectMany(account => Hero(account).Inventory).ToList();
        var listings = _market.Listings.ToList();
        var listing = listings.Count == 0 ? null : listings[random.Next(listings.Count)];
        return random.Next(4) switch
        {
            0 when Hero(accounts[accountIndex]).Inventory is { Count: > 0 } ownItems =>
                new ListOnMarket(ownItems[random.Next(ownItems.Count)].Id, random.Next(1, 3000)),
            1 when listing is not null => new WithdrawFromMarket(listing.Id),
            2 => new CollectMarketSales(),
            3 when items.Count > 0 && random.Next(4) == 0 => new ListOnMarket(items[random.Next(items.Count)].Id, Price),
            _ => new BuyFromMarket(listing?.Id ?? Guid.NewGuid(), listing?.Price ?? Price)
        };
    }

    private static CharacterSave Hero(AccountState state) => state.Characters.Values.Single();

    private static IEnumerable<Guid> ListItemIds(AccountState state)
    {
        return state.ListItems().OfType<ItemInstance>().Select(item => item.Id);
    }

    private static AccountState Give(AccountState state, IEnumerable<ItemInstance> items)
    {
        var hero = Hero(state);
        return state.WithCharacter(hero.Id, hero with { Inventory = [.. hero.Inventory, .. items] });
    }

    private static TContent Transfer<TContent>(TContent content)
    {
        return JsonSerializer.Deserialize<TContent>(
            JsonSerializer.Serialize(content, SafeJsonFile.SerializerOptions), SafeJsonFile.SerializerOptions)!;
    }

    private SaveReview Review(AccountState state, CharacterSave hero)
    {
        return _gate.Review(state, new ReceivedChanges
        {
            Characters = new Dictionary<Guid, CharacterSave> { [hero.Id] = Transfer(hero) }
        });
    }

    private Task<ActionResult> RunAsync(AccountState state, GameAction action, DateTimeOffset? now = null)
    {
        return _authority.RunAsync(
            state, state.Characters.Keys.FirstOrDefault(), Transfer(action), new MemoryItemExchange(), _market, now ?? Now);
    }

    private async Task<AccountState> CompleteAsync(AccountState state, GameAction action)
    {
        var result = await RunAsync(state, action);
        Assert.True(result.Outcome.IsCompleted, result.Outcome.FailureReason);
        return result.State;
    }

    private async Task AssertRefusedAsync(AccountState state, GameAction action)
    {
        var result = await RunAsync(state, action);
        Assert.False(result.Outcome.IsCompleted);
        Assert.Null(result.Change);
        Assert.Equal(state.Wallet, result.State.Wallet);
        Assert.Equal(ListItemIds(state), ListItemIds(result.State));
    }

    private async Task<AccountState> CreateAccountAsync(int itemCount)
    {
        var account = new AccountState(Guid.NewGuid(), new Dictionary<Guid, CharacterSave>());
        var state = await CompleteAsync(account, new CreateCharacter("Teste", Catalog.Classes[0].Id));
        var emptyState = state.WithCharacter(Hero(state).Id, Hero(state) with { Inventory = [], Equipment = [] });
        return Give(emptyState, Enumerable.Range(0, itemCount).Select(_ => _lootGenerator.Generate(30, LootQuality.Boss, 1f)))
            with { Wallet = new WalletSave(StartingGold) };
    }
}
