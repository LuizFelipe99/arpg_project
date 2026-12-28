using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arpg.Api.Tests;

public sealed class MarketPlayer
{
    private static readonly GameCatalog Catalog = new();

    private readonly AccountApi _api;
    private readonly Guid _characterId;
    private OnlineSaveStore _saves;

    private MarketPlayer(AccountApi api, OnlineSaveStore saves, Guid characterId)
    {
        _api = api;
        _saves = saves;
        _characterId = characterId;
        Board = new OnlineMarket(api, Catalog);
    }

    public OnlineMarket Board { get; }

    public IReadOnlyList<ItemInstance> Inventory => _saves.Find(_characterId.ToString("N"))!.Inventory;

    public long Gold => _saves.Read<WalletSave>(AccountDocument.Wallet)!.Gold;

    public static async Task<MarketPlayer> EnterAsync(ApiFixture fixture, string characterName, long gold)
    {
        var api = new AccountApi(fixture.Application.CreateClient());
        var session = await api.RegisterAsync(new Credentials($"m_{Guid.NewGuid():N}"[..16], "senha-de-teste"));
        api.UseToken(session.Content!.Token);
        var saves = new OnlineSaveStore((await api.LoadSavesAsync()).Content!);
        var reply = await api.RunAsync(
            saves.TakeRequest(null, new CreateCharacter(characterName, Catalog.Classes[0].Id))!);
        var characterId = saves.ReadOutcome(reply.Content!).CreatedCharacterId!.Value;
        var accountId = session.Content.Account.Id;
        var wallet = $$"""{"gold":{{gold}},"hunterMarks":0}""";
        await fixture.QueryAsync(database => database.Database.ExecuteSqlAsync(
            $"UPDATE account_saves SET wallet = {wallet}::jsonb WHERE account_id = {accountId}"));
        var player = new MarketPlayer(api, saves, characterId);
        await player.ReloadAsync();
        return player;
    }

    public Task<ApiResult<ChatMessageDocument>> ShowInChatAsync(string text, Guid itemId)
    {
        return _api.SendChatAsync(new ChatDraft(text, _characterId, itemId));
    }

    public async Task ReloadAsync()
    {
        _saves = new OnlineSaveStore((await _api.LoadSavesAsync()).Content!);
    }

    public async Task<ItemInstance> EarnItemAsync()
    {
        var kill = new KillLoot(new LootPlace("act1_map1", "normal", 1), "crawler", true, false);
        var item = (await RunAsync(new CollectLoot([kill]))).Loot[0].Items[0].Item;
        AddToInventory(item);
        Assert.Null((await _api.RunAsync(_saves.TakeRequest()!)).Failure);
        await ReloadAsync();
        return item;
    }

    public int CountCrystals(string crystalId)
    {
        return _saves.Find(_characterId.ToString("N"))!.Essences.GetValueOrDefault(crystalId);
    }

    public async Task ReceiveCrystalsAsync(ApiFixture fixture, string crystalId, int amount)
    {
        var essences = $$"""{"{{crystalId}}":{{amount}}}""";
        await fixture.QueryAsync(database => database.Database.ExecuteSqlAsync(
            $"UPDATE characters SET content = jsonb_set(content, ARRAY['essences'], {essences}::jsonb) WHERE id = {_characterId}"));
        await ReloadAsync();
    }

    public async Task<ActionOutcome> RunAsync(GameAction action) => await SendAsync(PrepareRequest(action));

    public ActionRequest PrepareRequest(GameAction action) => _saves.TakeRequest(_characterId, action)!;

    public async Task<ActionOutcome> SendAsync(ActionRequest request)
    {
        var result = await _api.RunAsync(request);
        Assert.True(result.Failure is null, result.Failure?.Message);
        var reply = result.Content!;
        _saves.Confirm(reply);
        if (_saves.ReadChange(reply) is { } change)
        {
            _saves.Apply(change, _characterId, Catalog);
        }

        return _saves.ReadOutcome(reply);
    }

    public async Task<ApiResult<ActionReply>> SendRawAsync(ActionRequest request) => await _api.RunAsync(request);

    public async Task<Guid> ListAsync(ItemInstance item, long price)
    {
        var outcome = await RunAsync(new ListOnMarket(item.Id, price));
        Assert.True(outcome.IsCompleted, outcome.FailureReason);
        return (await ListOwnAsync()).Single(listing => listing.Item.Id == item.Id && !listing.IsSold).Id;
    }

    public async Task<IReadOnlyList<OwnListing>> ListOwnAsync() => (await Board.ListOwnAsync()).Content!.Listings;

    public void AddToInventory(ItemInstance item)
    {
        var slotName = _characterId.ToString("N");
        var save = _saves.Find(slotName)!;
        _saves.Store(slotName, save with { Inventory = [.. save.Inventory, item] });
    }
}
