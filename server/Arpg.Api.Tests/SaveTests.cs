using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using ArpgBase.Accounts;
using ArpgBase.Core;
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
    public async Task SavesNeedASession()
    {
        var client = fixture.Application.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/saves")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync("/saves", new { })).StatusCode);
    }

    [Fact]
    public async Task TheGameClientStoresAndLoadsTheAccount()
    {
        var name = CreateName();
        var api = await RegisterAsync(name);
        var saves = await OpenAsync(api);
        var character = CreateCharacter("Herói çã");
        var slotName = StoreCharacter(saves, character);
        var wallet = new AccountWallet(saves);
        wallet.EarnHunterMarks(7);
        var stash = new AccountStash(saves, Catalog, () => { });
        stash.Reload();
        stash.Rename(0, "Espadas");

        Assert.Null((await SendAsync(api, saves)).Failure);
        Assert.False(saves.HasUnsentChanges);

        var reopenedSaves = await OpenAsync(await SignInAsync(name));
        Assert.Equal([slotName], reopenedSaves.ListSlots());
        Assert.True(JsonNode.DeepEquals(Describe(character), Describe(reopenedSaves.Find(slotName)!)));
        Assert.Equal(7, new AccountWallet(reopenedSaves).HunterMarks);
        var reopenedStash = new AccountStash(reopenedSaves, Catalog, () => { });
        reopenedStash.Reload();
        Assert.Equal("Espadas", reopenedStash.Tabs[0].Name);
    }

    [Fact]
    public async Task MovingAnItemToTheStashIsStoredAtOnce()
    {
        var name = CreateName();
        var api = await RegisterAsync(name);
        var saves = await OpenAsync(api);
        var save = CreateCharacter("Dono");
        var weapon = save.Equipment[ArpgBase.Items.EquipmentSlot.Weapon];
        var character = new Character(save with { Equipment = [], Inventory = [weapon] }, Catalog);
        var slotName = StoreCharacter(saves, character.ToSave());
        await SendAsync(api, saves);
        var stash = new AccountStash(saves, Catalog, () => saves.Store(slotName, character.ToSave()));
        stash.Reload();

        Assert.Equal(StashTransferResult.Completed, stash.Deposit(character.Inventory[0], character, 0));
        Assert.Null((await SendAsync(api, saves)).Failure);

        var snapshot = (await api.LoadSavesAsync()).Content!;
        var reopenedSaves = new OnlineSaveStore(snapshot);
        Assert.Equal(2, snapshot.Revision);
        Assert.Empty(reopenedSaves.Find(slotName)!.Inventory);
        Assert.Equal(weapon.Id, reopenedSaves.Read<StashSave>(AccountDocument.StashTabs)!.Tabs[0].Items[0].Id);
    }

    [Fact]
    public async Task RepeatingABatchAppliesItOnce()
    {
        var api = await RegisterAsync(CreateName());
        var saves = await OpenAsync(api);
        StoreCharacter(saves, CreateCharacter("Repetido"));
        var batch = saves.TakeBatch()!;

        var receipts = await Task.WhenAll(api.StoreSavesAsync(batch), api.StoreSavesAsync(batch));

        Assert.All(receipts, receipt => Assert.Equal(1, receipt.Content!.Revision));
        Assert.Single((await api.LoadSavesAsync()).Content!.Characters);
    }

    [Fact]
    public async Task AnOldRevisionIsRefused()
    {
        var api = await RegisterAsync(CreateName());
        var firstSaves = await OpenAsync(api);
        var secondSaves = await OpenAsync(api);
        StoreCharacter(firstSaves, CreateCharacter("Primeiro"));
        StoreCharacter(secondSaves, CreateCharacter("Segundo"));
        await SendAsync(api, firstSaves);

        var refusal = await SendAsync(api, secondSaves);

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
        var ownerSaves = await OpenAsync(ownerApi);
        var slotName = StoreCharacter(ownerSaves, CreateCharacter("Dono"));
        await SendAsync(ownerApi, ownerSaves);
        var otherApi = await RegisterAsync(CreateName());
        var otherSaves = await OpenAsync(otherApi);
        Assert.Empty(otherSaves.ListSlots());

        otherSaves.Store(slotName, CreateCharacter("Intruso"));
        await SendAsync(otherApi, otherSaves);
        otherSaves.Archive(slotName);
        await SendAsync(otherApi, otherSaves);

        Assert.Equal(["Dono"], await ListNamesAsync(ownerApi));
    }

    [Fact]
    public async Task AnArchivedCharacterLeavesTheListButStaysInTheDatabase()
    {
        var api = await RegisterAsync(CreateName());
        var saves = await OpenAsync(api);
        var slotName = StoreCharacter(saves, CreateCharacter("Arquivado"));
        await SendAsync(api, saves);
        saves.Archive(slotName);

        Assert.Null((await SendAsync(api, saves)).Failure);

        var characterId = Guid.Parse(slotName);
        Assert.Empty(await ListNamesAsync(api));
        Assert.True(await fixture.QueryAsync(database => database.Characters
            .AnyAsync(character => character.Id == characterId && character.ArchivedAt != null)));
    }

    [Fact]
    public async Task TheCharacterLimitIsKept()
    {
        var api = await RegisterAsync(CreateName());
        var saves = await OpenAsync(api);
        for (var position = 1; position <= 13; position++)
        {
            StoreCharacter(saves, CreateCharacter($"Herói {position}"));
        }

        Assert.Equal(ApiFailureKind.Rejected, (await SendAsync(api, saves)).Failure!.Kind);
        Assert.Empty(await ListNamesAsync(api));
    }

    [Fact]
    public async Task ImpossibleSavesAreRefusedAndTheLastGoodOneStays()
    {
        var api = await RegisterAsync(CreateName());
        var saves = await OpenAsync(api);
        var character = CreateCharacter("Honesto");
        var slotName = StoreCharacter(saves, character);
        await SendAsync(api, saves);

        saves.Store(slotName, character with
        {
            AttributePoints = new Dictionary<CharacterAttribute, int> { [CharacterAttribute.Strength] = 9999 }
        });
        Assert.Equal(ApiFailureKind.Rejected, (await SendAsync(api, saves)).Failure!.Kind);

        var newcomer = await OpenAsync(api);
        StoreCharacter(newcomer, CreateCharacter("Pronto") with { Level = 100 });
        Assert.Equal(ApiFailureKind.Rejected, (await SendAsync(api, newcomer)).Failure!.Kind);

        var copy = await OpenAsync(api);
        StoreCharacter(copy, character with { Name = "Cópia" });
        Assert.Equal(ApiFailureKind.Rejected, (await SendAsync(api, copy)).Failure!.Kind);

        var validSaves = await OpenAsync(api);
        Assert.Equal(["Honesto"], await ListNamesAsync(api));
        Assert.Empty(validSaves.Find(slotName)!.AttributePoints);
    }

    [Theory]
    [InlineData("""{"name":"","level":1}""")]
    [InlineData("""{"name":"Nome comprido demais aqui","level":1}""")]
    [InlineData("""{"name":"Herói","level":0}""")]
    [InlineData("""{"name":"Herói"}""")]
    [InlineData("""{"name":"Herói","level":1,"inventory":"nada"}""")]
    [InlineData("""{"name":"Her\u0000i","level":1}""")]
    [InlineData("[]")]
    public async Task UnknownDocumentsAreRefused(string content)
    {
        var api = await RegisterAsync(CreateName());
        var document = new CharacterDocument(Guid.NewGuid(), JsonSerializer.Deserialize<JsonElement>(content));

        var result = await api.StoreSavesAsync(new SaveBatch(Guid.NewGuid(), 0, [document], [], null, null, null));

        Assert.Equal(ApiFailureKind.Rejected, result.Failure!.Kind);
    }

    private static string CreateName() => $"t_{Guid.NewGuid():N}"[..16];

    private static JsonNode? Describe(CharacterSave save) => JsonSerializer.SerializeToNode(save, SafeJsonFile.SerializerOptions);

    private static CharacterSave CreateCharacter(string name)
    {
        return new CharacterFactory(Catalog, new Random()).Create(name, Catalog.Classes[0]);
    }

    private static string StoreCharacter(OnlineSaveStore saves, CharacterSave character)
    {
        var slotName = Guid.NewGuid().ToString("N");
        saves.Store(slotName, character);
        return slotName;
    }

    private static async Task<OnlineSaveStore> OpenAsync(AccountApi api)
    {
        return new OnlineSaveStore((await api.LoadSavesAsync()).Content!);
    }

    private static async Task<ApiResult<SaveReceipt>> SendAsync(AccountApi api, OnlineSaveStore saves)
    {
        var result = await api.StoreSavesAsync(saves.TakeBatch()!);
        if (result.Content is { } receipt)
        {
            saves.ConfirmBatch(receipt);
        }

        return result;
    }

    private static async Task<IEnumerable<string>> ListNamesAsync(AccountApi api)
    {
        var saves = await OpenAsync(api);
        return saves.ListSlots().Select(slotName => saves.Find(slotName)!.Name);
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
}
