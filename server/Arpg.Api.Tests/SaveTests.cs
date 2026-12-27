using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arpg.Api.Tests;

public sealed class SaveTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Password = "senha-de-teste";

    private static readonly GameCatalog Catalog = new();

    [Fact]
    public async Task ActionsNeedASession()
    {
        var client = fixture.Application.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/saves")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/actions", new { })).StatusCode);
    }

    [Fact]
    public async Task TheGameClientCreatesStoresAndLoadsTheAccount()
    {
        var name = CreateName();
        var game = await OpenAsync(await RegisterAsync(name));
        var characterId = await CreateCharacterAsync(game, "Herói çã");
        var stash = new AccountStash(game.Saves, Catalog, () => { });
        stash.Reload();
        stash.Rename(0, "Espadas");

        Assert.Null((await SendAsync(game)).Failure);
        Assert.False(game.Saves.HasUnsentChanges);

        var reopenedGame = await OpenAsync(await SignInAsync(name));
        Assert.Equal([characterId.ToString("N")], reopenedGame.Saves.ListSlots());
        Assert.Equal("Herói çã", Find(reopenedGame, characterId).Name);
        var reopenedStash = new AccountStash(reopenedGame.Saves, Catalog, () => { });
        reopenedStash.Reload();
        Assert.Equal("Espadas", reopenedStash.Tabs[0].Name);
    }

    [Fact]
    public async Task LootRolledByTheServerCanBeKeptAndStored()
    {
        var game = await OpenAsync(await RegisterAsync(CreateName()));
        var characterId = await CreateCharacterAsync(game, "Caçador");
        var reply = await SendAsync(game, characterId, new CollectLoot([CreateKill()]));
        var loot = game.Saves.ReadOutcome(reply.Content!).Loot[0].Items[0].Item;
        game.Saves.Apply(game.Saves.ReadChange(reply.Content!)!, characterId, Catalog);
        var character = new Character(Find(game, characterId), Catalog);
        Assert.True(character.Experience > 0f || character.Level > 1);
        Assert.True(character.TryCollect(loot));
        var stash = new AccountStash(
            game.Saves, Catalog, () => game.Saves.Store(characterId.ToString("N"), character.ToSave()));
        stash.Reload();
        Assert.Equal(StashTransferResult.Completed, stash.Deposit(loot, character, 0));

        Assert.Null((await SendAsync(game)).Failure);

        var reopenedGame = await OpenAsync(game.Api);
        Assert.DoesNotContain(Find(reopenedGame, characterId).Inventory, item => item.Id == loot.Id);
        Assert.Equal(loot.Id, reopenedGame.Saves.Read<StashSave>(AccountDocument.StashTabs)!.Tabs[0].Items[0].Id);
    }

    [Fact]
    public async Task RepeatingARequestAppliesItOnce()
    {
        var game = await OpenAsync(await RegisterAsync(CreateName()));
        var characterId = await CreateCharacterAsync(game, "Repetido");
        var request = game.Saves.TakeRequest(characterId, new CollectLoot([CreateKill()]))!;

        var replies = await Task.WhenAll(game.Api.RunAsync(request), game.Api.RunAsync(request));

        var itemIds = replies.Select(reply => game.Saves.ReadOutcome(reply.Content!).Loot[0].Items[0].Item.Id);
        Assert.Single(itemIds.Distinct());
        Assert.All(replies, reply => Assert.Equal(request.Revision + 1, reply.Content!.Revision));
    }

    [Fact]
    public async Task AnOldRevisionIsRefused()
    {
        var api = await RegisterAsync(CreateName());
        var firstGame = await OpenAsync(api);
        var secondGame = await OpenAsync(api);
        await CreateCharacterAsync(firstGame, "Primeiro");

        var refusal = await SendAsync(secondGame, null, new CreateCharacter("Segundo", Catalog.Classes[0].Id));

        Assert.Equal(ApiFailureKind.Rejected, refusal.Failure!.Kind);
        Assert.Equal(["Primeiro"], await ListNamesAsync(api));
    }

    [Fact]
    public async Task SigningInElsewhereClosesTheFirstGame()
    {
        var name = CreateName();
        var firstApi = await RegisterAsync(name);
        await SignInAsync(name);

        Assert.Equal(ApiFailureKind.SignedOut, (await firstApi.LoadSavesAsync()).Failure!.Kind);
    }

    [Fact]
    public async Task AccountsDoNotShareCharacters()
    {
        var ownerApi = await RegisterAsync(CreateName());
        var ownerGame = await OpenAsync(ownerApi);
        var characterId = await CreateCharacterAsync(ownerGame, "Dono");
        var otherGame = await OpenAsync(await RegisterAsync(CreateName()));
        Assert.Empty(otherGame.Saves.ListSlots());

        otherGame.Saves.Store(characterId.ToString("N"), Find(ownerGame, characterId));

        Assert.Equal(ApiFailureKind.Rejected, (await SendAsync(otherGame)).Failure!.Kind);
        Assert.Equal(["Dono"], await ListNamesAsync(ownerApi));
    }

    [Fact]
    public async Task AnArchivedCharacterLeavesTheListButStaysInTheDatabase()
    {
        var game = await OpenAsync(await RegisterAsync(CreateName()));
        var characterId = await CreateCharacterAsync(game, "Arquivado");
        game.Saves.Archive(characterId.ToString("N"));

        Assert.Null((await SendAsync(game)).Failure);

        Assert.Empty(await ListNamesAsync(game.Api));
        Assert.True(await fixture.QueryAsync(database => database.Characters
            .AnyAsync(character => character.Id == characterId && character.ArchivedAt != null)));
    }

    [Fact]
    public async Task TheCharacterLimitIsKept()
    {
        var game = await OpenAsync(await RegisterAsync(CreateName()));
        for (var position = 1; position <= 12; position++)
        {
            await CreateCharacterAsync(game, $"Herói {position}");
        }

        var reply = await SendAsync(game, null, new CreateCharacter("Sobrando", Catalog.Classes[0].Id));

        Assert.False(game.Saves.ReadOutcome(reply.Content!).IsCompleted);
        Assert.Equal(12, (await ListNamesAsync(game.Api)).Count());
    }

    [Fact]
    public async Task InventedValueIsRefusedAndTheLastGoodSaveStays()
    {
        var api = await RegisterAsync(CreateName());
        var game = await OpenAsync(api);
        var characterId = await CreateCharacterAsync(game, "Honesto");
        var character = Find(game, characterId);
        var item = new LootGenerator(Catalog, new Random(1)).Generate(50, LootQuality.Boss, 1f);
        CharacterSave[] inventedSaves =
        [
            character with { Inventory = [item] },
            character with { Inventory = [.. character.Equipment.Values] },
            character with { Essences = new() { [Catalog.Essences[0].Id] = 5 } },
            character with { AttributePoints = new() { [CharacterAttribute.Strength] = 9999 } }
        ];

        foreach (var inventedSave in inventedSaves)
        {
            var cheatedGame = await OpenAsync(api);
            cheatedGame.Saves.Store(characterId.ToString("N"), inventedSave);
            Assert.Equal(ApiFailureKind.Rejected, (await SendAsync(cheatedGame)).Failure!.Kind);
        }

        var richGame = await OpenAsync(api);
        new AccountWallet(richGame.Saves).TryExchange(1_000_000L);
        Assert.Equal(ApiFailureKind.Rejected, (await SendAsync(richGame)).Failure!.Kind);
        Assert.Empty(Find(await OpenAsync(api), characterId).Inventory);
    }

    [Fact]
    public async Task AnActionRewritesOnlyTheCharacterThatChanged()
    {
        var game = await OpenAsync(await RegisterAsync(CreateName()));
        var hunterId = await CreateCharacterAsync(game, "Caçador");
        var restingId = await CreateCharacterAsync(game, "Descansando");
        var restingTime = await FindUpdateTimeAsync(restingId);
        var hunterTime = await FindUpdateTimeAsync(hunterId);

        await EarnItemAsync(game, hunterId);

        Assert.Equal(restingTime, await FindUpdateTimeAsync(restingId));
        Assert.True(await FindUpdateTimeAsync(hunterId) > hunterTime);
        Assert.Equal("Descansando", Find(await OpenAsync(game.Api), restingId).Name);
    }

    [Fact]
    public async Task ACompressedRequestIsReadLikeAPlainOne()
    {
        var content = CompressedContent.Create(
            new Credentials(new string('a', 4096), Password),
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            isCompressionAccepted: true);

        var response = await fixture.Application.CreateClient().PostAsync("/accounts", content);

        Assert.Equal([CompressedContent.Encoding], content.Headers.ContentEncoding);
        Assert.Contains("InvalidName", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ATradeCrossesTwoAccounts()
    {
        var first = await OpenAsync(await RegisterAsync(CreateName()));
        var second = await OpenAsync(await RegisterAsync(CreateName()));
        var firstId = await CreateCharacterAsync(first, "Primeiro");
        var secondId = await CreateCharacterAsync(second, "Segundo");
        var firstItem = await EarnItemAsync(first, firstId);
        var secondItem = await EarnItemAsync(second, secondId);
        var tradeId = Guid.NewGuid();

        var replies = await Task.WhenAll(
            SendAsync(first, firstId, new OfferTrade(tradeId, [firstItem.Id], [ItemFingerprint.Create(secondItem)])),
            SendAsync(second, secondId, new OfferTrade(tradeId, [secondItem.Id], [ItemFingerprint.Create(firstItem)])));

        Assert.All(replies, reply => Assert.True(first.Saves.ReadOutcome(reply.Content!).IsCompleted));
        Assert.Equal(secondItem.Id, Assert.Single(Find(await OpenAsync(first.Api), firstId).Inventory).Id);
        Assert.Equal(firstItem.Id, Assert.Single(Find(await OpenAsync(second.Api), secondId).Inventory).Id);
    }

    [Fact]
    public async Task ADroppedItemGoesToASingleFinder()
    {
        var owner = await OpenAsync(await RegisterAsync(CreateName()));
        var finder = await OpenAsync(await RegisterAsync(CreateName()));
        var ownerId = await CreateCharacterAsync(owner, "Dono");
        var finderId = await CreateCharacterAsync(finder, "Achou");
        var item = await EarnItemAsync(owner, ownerId);
        await SendAsync(owner, ownerId, new DropItem(item.Id));

        var replies = await Task.WhenAll(
            SendAsync(owner, ownerId, new PickUpItem(item.Id)),
            SendAsync(finder, finderId, new PickUpItem(item.Id)));

        Assert.Single(replies, reply => owner.Saves.ReadOutcome(reply.Content!).IsCompleted);
        var ownerItems = Find(await OpenAsync(owner.Api), ownerId).Inventory;
        var finderItems = Find(await OpenAsync(finder.Api), finderId).Inventory;
        Assert.Equal(item.Id, Assert.Single(ownerItems.Concat(finderItems)).Id);
    }

    [Theory]
    [InlineData("""{"kind":"inventada"}""")]
    [InlineData("""{"kind":"forgeItems","itemIds":"nada"}""")]
    [InlineData("""{"kind":"createCharacter","name":"Her\u0000i","classId":"mage"}""")]
    [InlineData("[]")]
    public async Task UnknownActionsAreRefused(string action)
    {
        var api = await RegisterAsync(CreateName());

        var result = await api.RunAsync(new ActionRequest(
            Guid.NewGuid(), 0, null, null, JsonSerializer.Deserialize<JsonElement>(action)));

        Assert.Equal(ApiFailureKind.Rejected, result.Failure!.Kind);
    }

    private static string CreateName() => $"t_{Guid.NewGuid():N}"[..16];

    private static KillLoot CreateKill()
    {
        return new KillLoot(new LootPlace("act1_map1", "normal", 1), "crawler", true, false);
    }

    private static CharacterSave Find(OpenGame game, Guid characterId) => game.Saves.Find(characterId.ToString("N"))!;

    private static async Task<OpenGame> OpenAsync(AccountApi api)
    {
        return new OpenGame(api, new OnlineSaveStore((await api.LoadSavesAsync()).Content!));
    }

    private static async Task<Guid> CreateCharacterAsync(OpenGame game, string name)
    {
        var reply = await SendAsync(game, null, new CreateCharacter(name, Catalog.Classes[0].Id));
        return game.Saves.ReadOutcome(reply.Content!).CreatedCharacterId!.Value;
    }

    private static async Task<ItemInstance> EarnItemAsync(OpenGame game, Guid characterId)
    {
        var reply = await SendAsync(game, characterId, new CollectLoot([CreateKill()]));
        var item = game.Saves.ReadOutcome(reply.Content!).Loot[0].Items[0].Item;
        game.Saves.Apply(game.Saves.ReadChange(reply.Content!)!, characterId, Catalog);
        var save = Find(game, characterId);
        game.Saves.Store(characterId.ToString("N"), save with { Inventory = [.. save.Inventory, item] });
        Assert.Null((await SendAsync(game)).Failure);
        return item;
    }

    private static async Task<ApiResult<ActionReply>> SendAsync(
        OpenGame game, Guid? characterId = null, GameAction? action = null)
    {
        var result = await game.Api.RunAsync(game.Saves.TakeRequest(characterId, action)!);
        if (result.Content is { } reply)
        {
            game.Saves.Confirm(reply);
        }

        return result;
    }

    private static async Task<IEnumerable<string>> ListNamesAsync(AccountApi api)
    {
        var game = await OpenAsync(api);
        return game.Saves.ListSlots().Select(slotName => game.Saves.Find(slotName)!.Name);
    }

    private async Task<DateTimeOffset> FindUpdateTimeAsync(Guid characterId)
    {
        return await fixture.QueryAsync(database => database.Characters
            .Where(character => character.Id == characterId)
            .Select(character => character.UpdatedAt)
            .SingleAsync());
    }

    private async Task<AccountApi> RegisterAsync(string name)
    {
        return await EnterAsync(api => api.RegisterAsync(new Credentials(name, Password)));
    }

    private async Task<AccountApi> SignInAsync(string name)
    {
        return await EnterAsync(api => api.SignInAsync(new Credentials(name, Password)));
    }

    private async Task<AccountApi> EnterAsync(Func<AccountApi, Task<ApiResult<SignedInAccount>>> requestSession)
    {
        var api = new AccountApi(fixture.Application.CreateClient());
        var session = (await requestSession(api)).Content!;
        api.UseToken(session.Token);
        return api;
    }

    private sealed record OpenGame(AccountApi Api, OnlineSaveStore Saves);
}
