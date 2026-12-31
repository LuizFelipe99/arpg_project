using System.Text.Json;
using ArpgBase.Actions;
using ArpgBase.Authority;
using ArpgBase.Contracts;
using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.Rifts;
using ArpgBase.World;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class CheatTests
{
    private const string MonsterId = "crawler";

    private static readonly GameCatalog Catalog = new();
    private static readonly SaveLimits Limits = SaveLimits.Load() with { ContractProofStartWeek = 0 };
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static readonly LootPlace HuntPlace = new("act1_map1", "normal", 1);

    private readonly SaveGate _gate = new(Catalog, Limits);
    private readonly AccountAuthority _authority = new(Catalog, Limits);
    private readonly MemoryItemExchange _exchange = new();
    private readonly MemoryMarketBoard _market = new();

    [Fact]
    public async Task AContractIsNotPaidBeforeTheServerSeesTheDeeds()
    {
        var state = await CreateAccountAsync();
        foreach (var contract in ListContracts())
        {
            Assert.False((await RunAsync(state, new CompleteContract(contract.Id))).Outcome.IsCompleted);
            var proven = (await RunAsync(state, new CollectLoot(Prove(contract)))).State;
            Assert.Equal(contract.Marks, (await RunAsync(proven, new CompleteContract(contract.Id))).State.Wallet.HunterMarks);
        }
    }

    [Fact]
    public void EveryContractOfTheYearCanBeProven()
    {
        var witness = new ContractWitness(Catalog, Limits);
        var characterId = Guid.NewGuid();
        for (var week = 0; week < 52; week++)
        {
            var moment = Now.AddDays(7 * week);
            foreach (var contract in new ContractBoard(Catalog).CreateWeek(ContractWeek.FindKey(moment.UtcDateTime)))
            {
                var ledger = witness.Record(new AccountLedger(), characterId, new CollectLoot(Prove(contract)), moment);
                Assert.True(witness.HasProof(ledger, characterId, contract.Id, moment));
                Assert.False(witness.HasProof(ledger, Guid.NewGuid(), contract.Id, moment));
                Assert.False(witness.HasProof(ledger, characterId, contract.Id, moment.AddDays(7)));
            }
        }
    }

    [Fact]
    public async Task DisposableCharactersDoNotPrintHunterMarks()
    {
        var lenientLimits = Limits with { ContractProofStartWeek = int.MaxValue, MaximumCharactersCreatedPerDay = 1000 };
        var authority = new AccountAuthority(Catalog, lenientLimits);
        var state = new AccountState(Guid.NewGuid(), new Dictionary<Guid, CharacterSave>());
        var contract = ListContracts()[0];
        for (var round = 0; round < 40; round++)
        {
            state = (await RunAsync(state, new CreateCharacter("Falso", Catalog.Classes[0].Id), Now, authority)).State;
            var characterId = state.Characters.Keys.Single();
            state = (await RunAsync(state, new CompleteContract(contract.Id), Now, authority)).State;
            state = _gate.Review(state, new ReceivedChanges { ArchivedCharacterIds = [characterId] }).State!;
        }

        Assert.Equal((long)contract.Marks * Limits.MaximumContractPaymentsPerWeek, state.Wallet.HunterMarks);
    }

    [Fact]
    public async Task ReopeningTheGameDoesNotResetTheLimits()
    {
        var state = new AccountState(Guid.NewGuid(), new Dictionary<Guid, CharacterSave>());
        for (var round = 0; round < Limits.MaximumCharactersCreatedPerDay; round++)
        {
            state = (await RunAsync(state, new CreateCharacter("Falso", Catalog.Classes[0].Id))).State;
            state = _gate.Review(state, new ReceivedChanges { ArchivedCharacterIds = [.. state.Characters.Keys] }).State!;
            state = await _authority.OpenAsync(state, _exchange);
        }

        var creation = new CreateCharacter("Falso", Catalog.Classes[0].Id);
        Assert.False((await RunAsync(state, creation)).Outcome.IsCompleted);
        Assert.True((await RunAsync(state, creation, Now.AddDays(1))).Outcome.IsCompleted);
    }

    [Fact]
    public async Task QuestAndRiftProgressSentByTheGameIsIgnored()
    {
        var state = await CreateAccountAsync();
        var quest = Catalog.Quests.Chapters[0].Quests[0];
        var forged = Hero(state) with
        {
            QuestProgress = new() { [quest.Id] = quest.Amount },
            ClearedDifficultyIds = Catalog.Difficulties.Select(difficulty => difficulty.Id).ToList(),
            HighestRiftLevel = 30,
            DefeatedRiftBossIds = Catalog.RiftBosses.Select(boss => boss.Id).ToList(),
            TormentVictoryIds = Catalog.RiftBosses.Select(boss => boss.Id).ToList()
        };

        var reviewed = _gate.Review(state, Change(forged)).State!;

        Assert.Equal(0, Hero(reviewed).HighestRiftLevel);
        Assert.Empty(Hero(reviewed).DefeatedRiftBossIds);
        Assert.Empty(Hero(reviewed).TormentVictoryIds!);
        Assert.False((await RunAsync(reviewed, new ClaimQuest(quest.Id))).Outcome.IsCompleted);
    }

    [Fact]
    public async Task HonestRiftsAdvanceOnTheServerInOrder()
    {
        var state = await CreateAccountAsync();
        var cleared = Hero(state) with { ClearedDifficultyIds = Catalog.Difficulties.Select(difficulty => difficulty.Id).ToList() };
        state = _gate.Review(state, Change(cleared)).State!;
        var firstBoss = Catalog.RiftBosses[0];
        state = (await RunAsync(state, new CollectLoot([CompleteRift(3, true), CompleteRift(1, false)]))).State;
        Assert.Equal(0, Hero(state).HighestRiftLevel);
        for (var level = 1; level <= firstBoss.UnlockRiftLevel; level++)
        {
            state = (await RunAsync(state, new CollectLoot([CompleteRift(level, true)]))).State;
        }

        state = (await RunAsync(state, new CollectLoot([CompleteRift(firstBoss.UnlockRiftLevel + 1, true)]))).State;
        Assert.Equal(firstBoss.UnlockRiftLevel, Hero(state).HighestRiftLevel);
        state = (await RunAsync(state, new CollectLoot([Fight(firstBoss.UnlockRiftLevel, RiftFightMode.Normal)]))).State;
        state = (await RunAsync(state, new CollectLoot([CompleteRift(firstBoss.UnlockRiftLevel + 1, true)]))).State;

        Assert.Contains(firstBoss.Id, Hero(state).DefeatedRiftBossIds);
        Assert.Equal(firstBoss.UnlockRiftLevel + 1, Hero(state).HighestRiftLevel);
        Assert.Null(_gate.Review(state, Change(Hero(state))).Problem);
    }

    [Theory]
    [InlineData(RiftFightMode.Normal)]
    [InlineData(RiftFightMode.Torment)]
    [InlineData(RiftFightMode.Final)]
    public async Task NobodyKillsThousandsOfRiftBossesInOneHour(RiftFightMode mode)
    {
        var state = await CreateAccountAsync();
        var fight = Fight(Catalog.RiftBosses[0].UnlockRiftLevel, mode);
        var acceptedCount = 0;
        for (var minute = 0; minute < 50; minute++)
        {
            var result = await RunAsync(state, new CollectLoot(Enumerable.Repeat<LootSource>(fight, 20).ToList()), Now.AddMinutes(minute));
            state = result.State;
            acceptedCount += result.Outcome.Loot.Count;
        }

        Assert.Equal(mode == RiftFightMode.Normal ? Limits.Hourly.RiftBosses : Limits.Hourly.TormentedBosses, acceptedCount);
        Assert.True((await RunAsync(state, new CollectLoot([fight]), Now.AddHours(1))).Outcome.IsCompleted);
    }

    [Fact]
    public async Task ABossDisguisedAsACommonKillStillCountsAsABoss()
    {
        var state = await CreateAccountAsync();
        var boss = new KillLoot(HuntPlace, Catalog.Bosses[0].EnemyId, true, false);
        var result = await RunAsync(state, new CollectLoot([boss]));

        Assert.Equal(1, result.State.Ledger.RewardHour!.Bosses);
        Assert.Equal(0, result.State.Ledger.RewardHour.Kills);
    }

    [Fact]
    public async Task TheMerchantDoesNotRestockWithoutPause()
    {
        var state = (await RunAsync(await CreateAccountAsync(), new RestockMerchant())).State;

        Assert.False((await RunAsync(state, new RestockMerchant())).Outcome.IsCompleted);
        var later = Now.AddSeconds(Limits.MerchantRestockSeconds);
        Assert.True((await RunAsync(state, new RestockMerchant(), later)).Outcome.IsCompleted);
    }

    [Fact]
    public async Task ABackpackCannotBeStretched()
    {
        var generator = new LootGenerator(Catalog, new Random(5));
        var state = await CreateAccountAsync();
        var items = Enumerable.Range(0, Character.InventoryCapacity + 1).Select(_ => generator.Generate(1, LootQuality.Normal, 0f)).ToList();
        var loaded = state with { Ledger = state.Ledger with { LooseItems = items } };

        Assert.Null(_gate.Review(loaded, Change(Hero(state) with { Inventory = items.Take(Character.InventoryCapacity).ToList() })).Problem);
        Assert.NotNull(_gate.Review(loaded, Change(Hero(state) with { Inventory = items })).Problem);
    }

    [Fact]
    public async Task AFullKeyRingDoesNotSpendMarks()
    {
        var state = await CreateAccountAsync();
        var boss = Catalog.RiftBosses[0];
        var offer = Catalog.Contracts.Offers.First(candidate => candidate.Kind == HunterOfferKind.TormentKey);
        var hero = Hero(state) with
        {
            ClearedDifficultyIds = Catalog.Difficulties.Select(difficulty => difficulty.Id).ToList(),
            HighestRiftLevel = Catalog.Torment.MinimumRiftLevel,
            DefeatedRiftBossIds = Catalog.RiftBosses.Select(riftBoss => riftBoss.Id).ToList(),
            TormentKeys = new() { [TormentRules.FindKeyId(boss.Id)] = 999 }
        };
        state = state.WithCharacter(hero.Id, hero) with { Wallet = new WalletSave(0L, offer.Price) };

        var refused = await RunAsync(state, new BuyHunterOffer(offer.Id, EquipmentSlot.Ring, boss.Id));

        Assert.False(refused.Outcome.IsCompleted);
        Assert.Equal((long)offer.Price, refused.State.Wallet.HunterMarks);
    }

    [Theory]
    [InlineData("""{"kind":"forgeItems","itemIds":null}""")]
    [InlineData("""{"kind":"sellItems"}""")]
    [InlineData("""{"kind":"useCurrency","itemId":"00000000-0000-0000-0000-000000000001","currencyId":null}""")]
    [InlineData("""{"kind":"claimQuest","questId":null}""")]
    [InlineData("null")]
    public void AnIncompleteActionIsRefused(string content)
    {
        var isRefused = false;
        try
        {
            ActionDocument.Read(content);
        }
        catch (JsonException)
        {
            isRefused = true;
        }

        Assert.True(isRefused);
    }

    [Fact]
    public void EveryRealActionIsStillAccepted()
    {
        var itemId = Guid.NewGuid();
        List<GameAction> actions =
        [
            new UseCurrency(itemId, "chaos"),
            new UseCurrency(itemId, "anchor", StatType.MaximumHealth),
            new ForgeItems([itemId]),
            new RestockMerchant(),
            new BuyHunterOffer("oferta", EquipmentSlot.Ring, string.Empty),
            new CollectLoot([new KillLoot(HuntPlace, MonsterId, false, false), CompleteRift(1, true)]),
            new OfferTrade(itemId, [itemId], ["item"]),
            new ListOnMarket(itemId, 10L),
            new CollectMarketSales()
        ];
        foreach (var action in actions)
        {
            var content = JsonSerializer.Serialize(action, SafeJsonFile.SerializerOptions);
            Assert.Equal(content, JsonSerializer.Serialize(ActionDocument.Read(content), SafeJsonFile.SerializerOptions));
        }
    }

    [Fact]
    public void BrokenItemsFromOtherPlayersAreIgnored()
    {
        var integrity = new ItemIntegrity(Catalog);
        var item = new LootGenerator(Catalog, new Random(2)).Generate(20, LootQuality.Boss, 1f);
        Assert.True(integrity.IsWellFormed(item));
        Assert.False(integrity.IsWellFormed(null));
        Assert.False(integrity.IsWellFormed(item with { Stats = null! }));
        Assert.False(integrity.IsWellFormed(item with { Stats = [null!] }));
        Assert.False(integrity.IsWellFormed(item with { Stats = [new StatRoll((StatType)9999, 1f)] }));
        Assert.False(integrity.IsWellFormed(item with { Stats = [item.Stats[0] with { Value = float.MaxValue }] }));
        Assert.False(integrity.IsWellFormed(item with { SocketCount = int.MaxValue }));
        Assert.False(integrity.IsWellFormed(item with { Gems = [new SocketedGem("inventada", item.Stats[0])] }));
        Assert.False(integrity.IsWellFormed(item with { Gems = [new SocketedGem(Catalog.Gems[0].Id, null!)] }));
        Assert.False(integrity.IsWellFormed(item with { DefinitionId = "inventado" }));
        Assert.False(integrity.IsWellFormed(item with { ItemLevel = -1 }));
    }

    private static IReadOnlyList<WeeklyContract> ListContracts()
    {
        return new ContractBoard(Catalog).CreateWeek(ContractWeek.FindKey(Now.UtcDateTime));
    }

    private static List<LootSource> Prove(WeeklyContract contract)
    {
        LootSource source = contract.Kind switch
        {
            ContractKind.KillElites => new KillLoot(HuntPlace, MonsterId, true, false),
            ContractKind.OpenStrongboxes or ContractKind.CompleteMechanics => new TreasureLoot(HuntPlace, 1, LootQuality.Normal, 1f, 0, 0f),
            ContractKind.RiftWithoutDeath => CompleteRift(contract.Amount, true),
            ContractKind.RiftBossInTime => Fight(Catalog.FindRiftBoss(contract.Option!)!.UnlockRiftLevel, RiftFightMode.Normal),
            _ => new BossLoot(
                new LootPlace(Catalog.Zones.First(zone => zone.Kind == ZoneKind.Boss && zone.Act == contract.Amount).Id, contract.Option!, 1),
                Catalog.Bosses[0].EnemyId)
        };
        return Enumerable.Repeat(source, contract.RequiredProgress).ToList();
    }

    private static RiftCompletionLoot CompleteRift(int level, bool isInTime)
    {
        return new RiftCompletionLoot(new LootPlace(RiftZones.ArenaId, RiftZones.DifficultyId, 100, new RiftTicket(level, 1)), isInTime);
    }

    private static RiftBossLoot Fight(int level, RiftFightMode mode)
    {
        return new RiftBossLoot(new LootPlace(RiftZones.BossArenaId, RiftZones.DifficultyId, 100, new RiftTicket(level, 1, mode)));
    }

    private static CharacterSave Hero(AccountState state) => state.Characters.Values.Single();

    private static ReceivedChanges Change(CharacterSave hero)
    {
        return new ReceivedChanges { Characters = new Dictionary<Guid, CharacterSave> { [hero.Id] = hero } };
    }

    private async Task<AccountState> CreateAccountAsync()
    {
        var state = new AccountState(Guid.NewGuid(), new Dictionary<Guid, CharacterSave>());
        return (await RunAsync(state, new CreateCharacter("Teste", Catalog.Classes[0].Id))).State;
    }

    private Task<ActionResult> RunAsync(AccountState state, GameAction action) => RunAsync(state, action, Now, _authority);

    private Task<ActionResult> RunAsync(AccountState state, GameAction action, DateTimeOffset moment)
    {
        return RunAsync(state, action, moment, _authority);
    }

    private Task<ActionResult> RunAsync(AccountState state, GameAction action, DateTimeOffset moment, AccountAuthority authority)
    {
        return authority.RunAsync(state, state.Characters.Keys.FirstOrDefault(), action, _exchange, _market, moment);
    }
}
