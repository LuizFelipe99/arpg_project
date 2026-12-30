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
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class AuthorityTests
{
    private static readonly GameCatalog Catalog = new();
    private static readonly SaveLimits Limits = SaveLimits.Load();
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static readonly LootPlace HuntPlace = new("act1_map1", "normal", 1);

    private readonly SaveGate _gate = new(Catalog, Limits);
    private readonly AccountAuthority _authority = new(Catalog, Limits);
    private readonly MemoryItemExchange _exchange = new();
    private readonly MemoryMarketBoard _market = new();
    private readonly LootGenerator _lootGenerator = new(Catalog, new Random(7));

    [Fact]
    public async Task TheClientChangeMatchesTheServerForEveryCraft()
    {
        var state = await PrepareRichAccountAsync();
        var random = new Random(3);
        for (var step = 0; step < 400; step++)
        {
            var save = Hero(state);
            var item = save.Inventory[random.Next(save.Inventory.Count)];
            var essence = Catalog.Essences[random.Next(Catalog.Essences.Count)];
            var stat = item.Stats[random.Next(item.Stats.Count)].Stat;
            GameAction action = random.Next(5) switch
            {
                0 => new UseCurrency(item.Id, Catalog.Gems[random.Next(Catalog.Gems.Count)].Id),
                1 => new RemoveGems(item.Id),
                2 => new UpgradeGem(Catalog.Gems[random.Next(Catalog.Gems.Count)].Id),
                _ => new UseCurrency(item.Id, essence.Id, stat)
            };
            state = await RunAndMirrorAsync(state, action, false);
        }
    }

    [Fact]
    public async Task ShopsAndForgeRunOnTheServer()
    {
        var state = await PrepareRichAccountAsync();
        state = await RunAndMirrorAsync(state, new RestockMerchant());
        var offer = state.Ledger.Merchant.Stock[0];
        state = await RunAndMirrorAsync(state, new BuyItem(offer.Id));
        Assert.Contains(Hero(state).Inventory, item => item.Id == offer.Id);
        state = await RunAndMirrorAsync(state, new SellItems([offer.Id]));
        Assert.Equal(offer.Id, Assert.Single(state.Ledger.Merchant.SoldItems).Id);
        state = await RunAndMirrorAsync(state, new BuyItem(offer.Id));
        state = await RunAndMirrorAsync(state, new BuyStashTab());
        Assert.Equal(Catalog.Stash.StartingTabCount + 1, state.Stash!.Tabs.Count);
        state = await RunAndMirrorAsync(state, new BuyPotion(PotionType.Health));
        foreach (var hunterOffer in Catalog.Contracts.Offers)
        {
            state = await RunAndMirrorAsync(
                state, new BuyHunterOffer(hunterOffer.Id, EquipmentSlot.Ring, Catalog.RiftBosses[0].Id));
        }

        var definition = Catalog.Items.First(item => !item.IsExclusive);
        var ingredients = Enumerable.Range(0, 3)
            .Select(_ => _lootGenerator.Create(definition, Catalog.Rarities[0], 10))
            .ToList();
        state = Give(state, ingredients);
        state = await RunAndMirrorAsync(state, new ForgeItems(ingredients.Select(item => item.Id).ToList()));
        Assert.DoesNotContain(Hero(state).Inventory, item => item.Id == ingredients[0].Id);
    }

    [Fact]
    public async Task LootIsOnlyAcceptedAfterTheServerRollsIt()
    {
        var state = await CreateAccountAsync();
        var outcome = await RunAsync(state, new CollectLoot(Enumerable.Range(0, 50)
            .Select(_ => new KillLoot(HuntPlace, "crawler", true, false))
            .ToList<LootSource>()));
        Assert.Equal(50, outcome.Outcome.Loot.Count);
        state = outcome.State;
        Assert.True(Hero(state).Level > 1);
        var loot = outcome.Outcome.Loot[0].Items[0].Item;
        var gold = outcome.Outcome.Loot.Sum(bundle => bundle.Gold.Sum());
        var hero = Hero(state) with { Inventory = [.. Hero(state).Inventory, loot] };

        var collected = Review(state, hero, new WalletSave(gold));
        Assert.Null(collected.Problem);
        Assert.NotNull(Review(collected.State!, hero, new WalletSave(gold + 1)).Problem);
        Assert.NotNull(Review(state, hero, new WalletSave(gold + 1)).Problem);
        var copy = hero with { Inventory = [.. hero.Inventory, loot] };
        Assert.NotNull(Review(state, copy, null).Problem);
        var strongLoot = loot with { Stats = [loot.Stats[0] with { Value = 9999f }, .. loot.Stats.Skip(1)] };
        Assert.NotNull(Review(state, hero with { Inventory = [strongLoot] }, null).Problem);
    }

    [Fact]
    public async Task EveryLootSourceSurvivesTheRoundTrip()
    {
        var state = await CreateAccountAsync();
        var boss = Catalog.RiftBosses[0];
        var riftPlace = new LootPlace(RiftZones.ArenaId, RiftZones.DifficultyId, 100, new RiftTicket(30, 1));
        var bossPlace = new LootPlace(
            RiftZones.BossArenaId, RiftZones.DifficultyId, 100, new RiftTicket(boss.UnlockRiftLevel, 1, RiftFightMode.Torment));
        var sources = new List<LootSource>
        {
            new BossLoot(riftPlace, Catalog.Bosses[0].EnemyId),
            new TreasureLoot(HuntPlace, 3, LootQuality.Elite, 2f, 1, 0.5f),
            new RiftCompletionLoot(riftPlace, true),
            new RiftBossLoot(bossPlace)
        };

        for (var attempt = 0; attempt < 30; attempt++)
        {
            state = await RunAndMirrorAsync(state, new CollectLoot(sources));
        }

        Assert.NotEmpty(Hero(state).BossFragments);
        Assert.NotEmpty(Hero(state).TormentKeys);
    }

    [Fact]
    public async Task InventedLootSourcesAreRefused()
    {
        var state = await CreateAccountAsync();
        LootSource[] inventedSources =
        [
            new KillLoot(HuntPlace, "monstro_inventado", true, false),
            new KillLoot(HuntPlace with { ZoneId = "mapa_inventado" }, "crawler", true, false),
            new RiftCompletionLoot(HuntPlace, true),
            new RiftBossLoot(new LootPlace(RiftZones.BossArenaId, RiftZones.DifficultyId, 100, new RiftTicket(99999, 1)))
        ];

        foreach (var source in inventedSources)
        {
            Assert.False((await RunAsync(state, new CollectLoot([source]))).Outcome.IsCompleted);
        }
    }

    [Fact]
    public async Task OnlyTheServerRaisesLevelsAndPoints()
    {
        var state = await CreateAccountAsync();
        var reviewed = Review(state, Hero(state) with { Level = 100, ParagonLevel = 50 }, null).State!;
        Assert.Equal(1, Hero(reviewed).Level);
        Assert.Equal(0, Hero(reviewed).ParagonLevel);
        Assert.NotNull(Review(state, Hero(state) with
        {
            AttributePoints = new Dictionary<CharacterAttribute, int> { [CharacterAttribute.Strength] = 500 }
        }, null).Problem);
        Assert.NotNull(Review(state, Hero(state) with { Essences = new() { ["chaos"] = 1 } }, null).Problem);
        Assert.NotNull(Review(state, Hero(state) with { SkillRanks = null! }, null).Problem);
        Assert.NotNull(Review(state, Hero(state), new WalletSave(0L, 5L)).Problem);
        Assert.NotNull(_gate.Review(state, new ReceivedChanges
        {
            Characters = new Dictionary<Guid, CharacterSave> { [Guid.NewGuid()] = Hero(state) }
        }).Problem);
    }

    [Fact]
    public async Task ACharacterFromAnOlderPointRuleGetsThePointsBackAndKeepsSaving()
    {
        var state = await CreateAccountAsync();
        var skillId = Catalog.FindTrees(Catalog.Classes[0])[0].Nodes.First(node => node.RequiredLevel == 1).Id;
        var veteran = Hero(state) with { Level = 6, SkillRanks = new() { [skillId] = 7 } };
        state = state.WithCharacter(veteran.Id, veteran);

        Assert.NotNull(Review(state, veteran, null).Problem);
        var reopened = new Character(veteran, Catalog).ToSave();

        Assert.Equal(0, reopened.SkillRanks.Values.Sum());
        Assert.Null(Review(state, reopened, null).Problem);
        state = await RunAndMirrorAsync(state, new CollectLoot([new KillLoot(HuntPlace, "crawler", true, false)]));
        Assert.Equal(0, Hero(state).SkillRanks.Values.Sum());
    }

    [Fact]
    public async Task AnAuraIsOnlyWornAfterItIsUnlocked()
    {
        var newcomer = Hero(await CreateAccountAsync()) with { AuraId = "nightmare_wisps" };
        var veteran = newcomer with { ClearedDifficultyIds = ["normal", "nightmare"] };

        Assert.Equal("none", new Character(newcomer, Catalog).ToSave().AuraId);
        Assert.Equal("nightmare_wisps", new Character(veteran, Catalog).ToSave().AuraId);
        Assert.Equal("none", new Character(newcomer with { AuraId = null }, Catalog).Auras.Worn.Id);
        Assert.Equal("leather", new Character(newcomer with { CompanionOutfitId = "sailor" }, Catalog).ToSave().CompanionOutfitId);
        Assert.Equal("none", new Character(newcomer with { TitleId = "sleepless" }, Catalog).ToSave().TitleId);
        Assert.Equal("sleepless", new Character(veteran with { TitleId = "sleepless" }, Catalog).ToSave().TitleId);
        Assert.Equal("sailor", new Character(veteran with { CompanionOutfitId = "sailor" }, Catalog).ToSave().CompanionOutfitId);
    }

    [Fact]
    public async Task ProgressFollowsTheOrderOfTheGame()
    {
        var state = await CreateAccountAsync();
        var difficulties = Catalog.Difficulties.Select(difficulty => difficulty.Id).ToList();
        var firstBoss = Catalog.RiftBosses[0];
        var veteran = Hero(state) with { ClearedDifficultyIds = difficulties, HighestRiftLevel = firstBoss.UnlockRiftLevel };

        Assert.Null(Review(state, veteran, null).Problem);
        Assert.Null(Review(state, Hero(state) with { ClearedDifficultyIds = [difficulties[0]], DifficultyId = difficulties[1] }, null).Problem);
        Assert.NotNull(Review(state, Hero(state) with { ClearedDifficultyIds = [difficulties[1]] }, null).Problem);
        Assert.NotNull(Review(state, Hero(state) with { DifficultyId = difficulties[1] }, null).Problem);
        var skipped = veteran with { HighestRiftLevel = firstBoss.UnlockRiftLevel + 1 };
        Assert.NotNull(Review(state.WithCharacter(skipped.Id, skipped), skipped, null).Problem);
    }

    [Fact]
    public async Task AContractIsPaidOncePerWeek()
    {
        var state = await CreateAccountAsync();
        var contract = new ContractBoard(Catalog).CreateWeek(ContractWeek.FindCurrentKey())[0];

        var paid = await RunAsync(state, new CompleteContract(contract.Id));
        Assert.Equal(contract.Marks, paid.Change!.HunterMarks);
        Assert.False((await RunAsync(paid.State, new CompleteContract(contract.Id))).Outcome.IsCompleted);
    }

    [Fact]
    public async Task AQuestIsPaidOnceAndOnlyWhenComplete()
    {
        var state = await CreateAccountAsync();
        var quest = Catalog.Quests.Chapters[0].Quests[0];
        var claim = new ClaimQuest(quest.Id);
        Assert.False((await RunAsync(state, claim)).Outcome.IsCompleted);

        var kills = Enumerable.Repeat<LootSource>(new KillLoot(HuntPlace, "crawler", false, false), quest.Amount).ToList();
        state = (await RunAsync(state, new CollectLoot(kills))).State;
        var gold = state.Wallet?.Gold ?? 0L;
        state = await RunAndMirrorAsync(state, claim);

        Assert.Equal(gold + quest.Reward.Gold, state.Wallet!.Gold);
        Assert.Contains(quest.Id, Hero(state).ClaimedQuestIds);
        Assert.False((await RunAsync(state, claim)).Outcome.IsCompleted);
        var forged = Review(state, Hero(state) with { ClaimedQuestIds = [] }, null).State!;
        Assert.False((await RunAsync(forged, claim)).Outcome.IsCompleted);
    }

    [Fact]
    public async Task AnEliteQuestDeliversEquipmentForTheWeakestSlot()
    {
        var state = await CreateAccountAsync();
        var quest = FindEquipmentQuest();
        state = state.WithCharacter(Hero(state).Id, CompleteQuest(Hero(state), quest));
        var hero = new Character(Hero(state), Catalog);
        var weakestSlot = new QuestSupplier(Catalog, hero, new LootGenerator(Catalog, new Random(1))).FindWeakestSlot();

        var claimed = await RunAsync(state, new ClaimQuest(quest.Id));

        var item = claimed.Outcome.Item!;
        Assert.Equal(quest.Reward.Equipment!.RarityId, item.RarityId);
        Assert.Equal(weakestSlot, Catalog.GetItem(item.DefinitionId).Slot);
        Assert.True(hero.CanUse(item));
        Assert.Contains(Hero(claimed.State).Inventory, carried => carried.Id == item.Id);
        Assert.NotNull(Review(claimed.State, Hero(claimed.State), null).State);
    }

    [Fact]
    public async Task AFullBackpackKeepsTheQuestRewardForLater()
    {
        var state = await CreateAccountAsync();
        var quest = FindEquipmentQuest();
        var generator = new LootGenerator(Catalog, new Random(1));
        var items = Enumerable.Range(0, Character.InventoryCapacity)
            .Select(_ => generator.Generate(1, LootQuality.Normal, 0f))
            .ToList();
        var hero = CompleteQuest(Hero(state), quest) with { Inventory = items };
        state = state.WithCharacter(hero.Id, hero);

        var refused = await RunAsync(state, new ClaimQuest(quest.Id));

        Assert.False(refused.Outcome.IsCompleted);
        Assert.Same(state, refused.State);
        Assert.DoesNotContain(quest.Id, Hero(refused.State).ClaimedQuestIds);
    }

    [Fact]
    public async Task CrystalsDoNotTakeBackpackSlots()
    {
        var state = await CreateAccountAsync();
        var generator = new LootGenerator(Catalog, new Random(1));
        var items = Enumerable.Range(0, Character.InventoryCapacity)
            .Select(_ => generator.Generate(1, LootQuality.Normal, 0f))
            .ToList();
        var fullHero = new Character(Hero(state) with { Inventory = items }, Catalog);
        var crystalHero = new Character(Hero(state) with { Inventory = items.Take(items.Count - 1).ToList() }, Catalog);
        var currencyIds = Catalog.Essences.Select(essence => essence.Id).Concat(Catalog.Gems.Select(gem => gem.Id)).ToList();

        Assert.True(fullHero.IsInventoryFull);
        Assert.All(currencyIds, currencyId => Assert.True(fullHero.TryCollectCurrency(currencyId)));
        Assert.All(currencyIds, currencyId => Assert.True(crystalHero.TryCollectCurrency(currencyId)));
        Assert.Equal(currencyIds.Count, fullHero.CarriedCurrencyCount);
        Assert.True(crystalHero.TryCollect(items[^1]));
    }

    [Fact]
    public void EveryCrystalHasItsPlaceOnTheBoard()
    {
        var currencyIds = Catalog.Essences.Select(essence => essence.Id).Concat(Catalog.Gems.Select(gem => gem.Id));
        var groupsById = Catalog.StashCurrencyGroups.ToDictionary(group => group.Id);

        Assert.Equal(currencyIds.Order(), Catalog.StashCurrencySlots.Select(slot => slot.CurrencyId).Order());
        Assert.All(Catalog.StashCurrencySlots, slot =>
        {
            Assert.InRange(slot.Row, 0, groupsById[slot.GroupId].Rows - 1);
            Assert.InRange(slot.Column, 0, groupsById[slot.GroupId].Columns - 1);
        });
    }

    [Fact]
    public async Task LootBeyondAnyHumanPaceIsRefused()
    {
        var state = await CreateAccountAsync();
        var kills = new CollectLoot(Enumerable
            .Repeat<LootSource>(new KillLoot(HuntPlace, "crawler", false, false), Limits.LootSourcesPerRequest)
            .ToList());
        for (var request = 0; request < Limits.MaximumKillsPerMinute / Limits.LootSourcesPerRequest; request++)
        {
            state = (await RunAsync(state, kills)).State;
        }

        var refused = await RunAsync(state, kills);

        Assert.False(refused.Outcome.IsCompleted);
        Assert.Same(state, refused.State);
        Assert.NotNull(refused.PaceWarning);
    }

    [Fact]
    public async Task TheWholeWorldOpensWithoutAnyQuest()
    {
        var state = await CreateAccountAsync();
        var hero = new Character(Hero(state), Catalog);
        foreach (var difficulty in Catalog.Difficulties)
        {
            Assert.True(hero.World.HasUnlocked(difficulty));
            hero.World.SelectDifficulty(difficulty);
            foreach (var zone in Catalog.Zones)
            {
                hero.World.TryUnlock(zone);
            }

            hero.World.ClearDifficulty();
        }

        Assert.True(hero.World.HasUnlockedRifts);
        Assert.Empty(hero.Quests.ClaimedIds);
        Assert.NotNull(Review(state, hero.ToSave(), null).State);
    }

    [Fact]
    public async Task AQuestOfALockedActIsNotPaid()
    {
        var state = await CreateAccountAsync();
        var quest = Catalog.Quests.Chapters[1].Quests[0];
        var hero = Hero(state) with { QuestProgress = new() { [quest.Id] = quest.Amount } };
        state = state.WithCharacter(hero.Id, hero);

        Assert.False((await RunAsync(state, new ClaimQuest(quest.Id))).Outcome.IsCompleted);
    }

    [Fact]
    public void EveryQuestPointsToSomethingThatExists()
    {
        var quests = Catalog.Quests.Chapters.SelectMany(chapter => chapter.Quests).ToList();
        Assert.Equal(quests.Count, quests.Select(quest => quest.Id).Distinct().Count());
        foreach (var quest in quests)
        {
            Assert.True(quest.Amount > 0);
            if (quest.Kind is Quests.QuestKind.KillInZone or Quests.QuestKind.ReachZone)
            {
                Assert.NotNull(Catalog.GetZone(quest.TargetId!));
            }

            if (quest.Reward.EssenceId is { } essenceId)
            {
                Assert.NotNull(Catalog.GetEssence(essenceId));
            }

            if (quest.Reward.Equipment is { } equipment)
            {
                Assert.True(equipment.ItemLevel >= Catalog.GetRarity(equipment.RarityId).MinimumItemLevel);
            }
        }
    }

    [Fact]
    public void EveryVillagerAsksForSomethingInTheirChapter()
    {
        foreach (var villager in Catalog.Villagers.Villagers)
        {
            var chapter = Catalog.Quests.Chapters.Single(candidate => candidate.Id == villager.ChapterId);
            Assert.Contains(chapter.Quests, quest => quest.Giver == villager.Name);
        }
    }

    [Fact]
    public async Task AFoundMemoryStaysInTheSave()
    {
        var hero = new Character(Hero(await CreateAccountAsync()), Catalog);
        var memory = Catalog.Memories[0];
        hero.Memories.Find(memory);

        var reopened = new Character(hero.ToSave(), Catalog);

        Assert.True(reopened.Memories.IsFound(memory));
        Assert.Single(reopened.ToSave().FoundMemoryIds);
        Assert.All(Catalog.Memories, known => Assert.Contains(Catalog.Zones, zone => zone.Id == known.ZoneId));
    }

    [Fact]
    public async Task ATradeGivesBothSidesOrNothing()
    {
        var first = await PrepareRichAccountAsync();
        var second = await PrepareRichAccountAsync();
        var given = Hero(first).Inventory[0];
        var wanted = Hero(second).Inventory[1];
        var tradeId = Guid.NewGuid();
        var offer = new OfferTrade(tradeId, [given.Id], [ItemFingerprint.Create(wanted)]);

        first = (await RunAsync(first, offer)).State;
        Assert.DoesNotContain(Hero(first).Inventory, item => item.Id == given.Id);
        var mismatch = await RunAsync(second, new OfferTrade(tradeId, [Hero(second).Inventory[2].Id], offer.ExpectedItems));
        Assert.False(mismatch.Outcome.IsCompleted);
        var settled = await RunAsync(second, new OfferTrade(tradeId, [wanted.Id], [ItemFingerprint.Create(given)]));
        Assert.True(settled.Outcome.IsCompleted);
        Assert.Contains(Hero(settled.State).Inventory, item => item.Id == given.Id);
        first = await _authority.OpenAsync(first, _exchange);
        Assert.Contains(Hero(first).Inventory, item => item.Id == wanted.Id);
        Assert.False((await RunAsync(first, new CheckTrade(tradeId))).Outcome.IsCompleted);
    }

    [Fact]
    public async Task ACancelledTradeReturnsTheItems()
    {
        var state = await PrepareRichAccountAsync();
        var given = Hero(state).Inventory[0];
        var tradeId = Guid.NewGuid();
        state = (await RunAsync(state, new OfferTrade(tradeId, [given.Id], []))).State;
        Assert.True((await RunAsync(state, new CheckTrade(tradeId))).Outcome.IsWaitingForPartner);

        state = (await RunAsync(state, new CancelTrade(tradeId))).State;

        Assert.Contains(Hero(state).Inventory, item => item.Id == given.Id);
    }

    [Fact]
    public async Task ADroppedItemHasASingleNewOwner()
    {
        var owner = await PrepareRichAccountAsync();
        var finder = await CreateAccountAsync();
        var item = Hero(owner).Inventory[0];
        owner = (await RunAsync(owner, new DropItem(item.Id))).State;

        finder = (await RunAsync(finder, new PickUpItem(item.Id))).State;

        Assert.Contains(Hero(finder).Inventory, carried => carried.Id == item.Id);
        Assert.False((await RunAsync(owner, new PickUpItem(item.Id))).Outcome.IsCompleted);
        Assert.NotNull(Review(owner, Hero(owner) with { Inventory = [item] }, null).Problem);
    }

    private static QuestDefinition FindEquipmentQuest()
    {
        return Catalog.Quests.Chapters[0].Quests.First(quest => quest.Reward.Equipment is not null);
    }

    private static CharacterSave CompleteQuest(CharacterSave hero, QuestDefinition quest)
    {
        return hero with { QuestProgress = new() { [quest.Id] = quest.Amount } };
    }

    private static CharacterSave Hero(AccountState state) => state.Characters.Values.Single();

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

    private SaveReview Review(AccountState state, CharacterSave hero, WalletSave? wallet)
    {
        return _gate.Review(state, new ReceivedChanges
        {
            Characters = new Dictionary<Guid, CharacterSave> { [hero.Id] = Transfer(hero) },
            Wallet = wallet
        });
    }

    private Task<ActionResult> RunAsync(AccountState state, GameAction action)
    {
        return _authority.RunAsync(state, state.Characters.Keys.FirstOrDefault(), Transfer(action), _exchange, _market, Now);
    }

    private async Task<AccountState> CreateAccountAsync()
    {
        var account = new AccountState(Guid.NewGuid(), new Dictionary<Guid, CharacterSave>());
        return (await RunAsync(account, new CreateCharacter("Teste", Catalog.Classes[0].Id))).State;
    }

    private async Task<AccountState> PrepareRichAccountAsync()
    {
        var state = Give(
            await CreateAccountAsync(),
            Enumerable.Range(0, 20).Select(_ => _lootGenerator.Generate(60, LootQuality.Boss, 1f)));
        var hero = Hero(state) with
        {
            Level = 80,
            ClearedDifficultyIds = Catalog.Difficulties.Select(difficulty => difficulty.Id).ToList(),
            HighestRiftLevel = 30,
            DefeatedRiftBossIds = Catalog.RiftBosses.Select(boss => boss.Id).ToList(),
            Essences = Catalog.Essences.ToDictionary(essence => essence.Id, _ => 50),
            Gems = Catalog.Gems.Take(12).ToDictionary(gem => gem.Id, _ => 20)
        };
        return state.WithCharacter(hero.Id, hero) with { Wallet = new WalletSave(100_000_000L, 10_000L) };
    }

    private async Task<AccountState> RunAndMirrorAsync(AccountState state, GameAction action, bool isRequired = true)
    {
        var saves = new MemorySaveStore(state);
        var character = new Character(Hero(state), Catalog);
        var wallet = new AccountWallet(saves);
        var stash = new AccountStash(saves, Catalog, () => { });
        stash.Reload();

        var result = await RunAsync(state, action);
        Assert.True(result.Outcome.IsCompleted || !isRequired);
        if (result.Change is not { } change)
        {
            return result.State;
        }

        Transfer(change).ApplyTo(character, wallet, stash);
        var review = _gate.Review(result.State, new ReceivedChanges
        {
            Characters = new Dictionary<Guid, CharacterSave> { [Hero(state).Id] = Transfer(character.ToSave()) },
            Stash = Transfer(saves.Read<StashSave>(AccountDocument.StashTabs)),
            Wallet = Transfer(new WalletSave(wallet.Gold, wallet.HunterMarks))
        });
        Assert.Null(review.Problem);
        Assert.Equal(result.State.Wallet, review.State!.Wallet);
        Assert.Equal(Describe(Hero(result.State)), Describe(character.ToSave()));
        return review.State;
    }

    private static string Describe(CharacterSave save)
    {
        return string.Join('\n', save.Inventory.Select(ItemFingerprint.Create).Order())
            + string.Join(',', save.Essences.Concat(save.Gems).OrderBy(entry => entry.Key))
            + $"{save.Level} {save.Experience} {save.ParagonLevel} {save.ParagonExperience}";
    }
}
