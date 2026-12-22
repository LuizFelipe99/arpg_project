using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Items;

public partial class LootSpawner : Node2D
{
    private const string ProfaneRarityId = "profane";
    private const string AscensionEssenceId = "ascension";
    private const float ScatterDistance = 34f;
    private const float BossRewardDistance = 110f;
    private const string GoldColorHex = "ffd466";
    private const float InteractReach = 70f;
    private const float WalkReach = 36f;
    private const float MinimumDropDistance = 40f;
    private const float MaximumDropDistance = 75f;
    private const double DroppedItemLifetimeSeconds = 600d;
    private const string EssenceDropScenePath = "res://scenes/EssenceDrop.tscn";
    private const string DroppedItemWarning = "Itens no chão somem em 10 minutos, ao sair do mapa ou ao fechar o jogo";

    [Export] private PackedScene _lootDropScene = null!;
    [Export] private PackedScene _potionDropScene = null!;
    [Export] private PackedScene _goldDropScene = null!;
    [Export] private CombatEffects _effects = null!;

    private GameCatalog _catalog = null!;
    private LootGenerator _lootGenerator = null!;
    private AccountWallet _wallet = null!;
    private Random _random = null!;
    private Player _player = null!;
    private PackedScene _essenceDropScene = null!;
    private LootSpecialty? _currentSpecialty;
    private bool _hasWarnedAboutDroppedItems;

    public event Action? ItemCollected;
    public event Action<int>? SharedItemClaimed;
    public event Action<ItemInstance, bool>? ItemDropped;

    public void Initialize(
        GameCatalog catalog,
        LootGenerator lootGenerator,
        AccountWallet wallet,
        Random random,
        Player player)
    {
        _player = player;
        _catalog = catalog;
        _wallet = wallet;
        _random = random;
        _lootGenerator = lootGenerator;
        _essenceDropScene = GD.Load<PackedScene>(EssenceDropScenePath);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("interact") || !_player.IsAlive || FindNearestItem() is not { } lootDrop)
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        CollectItem(lootDrop, _player);
    }

    public void UseZone(ZoneDefinition zone)
    {
        _currentSpecialty = zone.Specialty;
    }

    public void DropFrom(Enemy enemy)
    {
        var position = enemy.GlobalPosition;
        if (enemy.IsElite || _random.NextSingle() < enemy.Definition.DropChance)
        {
            var item = _lootGenerator.Generate(
                enemy.Level,
                enemy.IsElite ? LootQuality.Elite : LootQuality.Normal,
                enemy.Difficulty.RarityBonus,
                _currentSpecialty);
            Callable.From(() => SpawnItem(item, position)).CallDeferred();
        }

        foreach (var potion in _catalog.Potions.Where(potion => _random.NextSingle() < potion.DropChance))
        {
            var potionPosition = position + CalculateScatter();
            Callable.From(() => SpawnPotion(potion, potionPosition)).CallDeferred();
        }

        DropEssences(position, enemy.IsElite ? LootQuality.Elite : LootQuality.Normal);
        DropGem(position, enemy.IsElite ? LootQuality.Elite : LootQuality.Normal);
        if (!_catalog.Economy.IsDroppingGold(enemy, _random))
        {
            return;
        }

        var gold = _catalog.Economy.CalculateGold(enemy, _random);
        var goldPosition = position + CalculateScatter();
        Callable.From(() => SpawnGold(gold, goldPosition)).CallDeferred();
    }

    public void DropBossReward(Boss boss, float uniqueChanceBonus = 0f)
    {
        var position = boss.GlobalPosition;
        var itemCount = boss.Traits.RewardCount;
        for (var itemIndex = 0; itemIndex < itemCount; itemIndex++)
        {
            var offset = Vector2.FromAngle(Mathf.Tau * itemIndex / itemCount) * BossRewardDistance;
            var item = _lootGenerator.Generate(boss.Level, LootQuality.Boss, boss.Difficulty.RarityBonus);
            Callable.From(() => SpawnItem(item, position + offset)).CallDeferred();
        }

        DropEssences(position, LootQuality.Boss);
        DropGem(position, LootQuality.Boss);
        DropUnique(boss, position, uniqueChanceBonus);
        DropBuildItem(boss, position);
        GrantFragments(boss);
    }

    public void DropTormentSpoils(Vector2 position, int itemLevel, float profaneChance, int ascensionEssenceCount)
    {
        if (_random.NextSingle() < profaneChance)
        {
            var profaneRarity = _catalog.GetRarity(ProfaneRarityId);
            var item = _lootGenerator.GenerateWithRarity(itemLevel, profaneRarity);
            Callable.From(() =>
            {
                SpawnItem(item, position);
                _effects.ShowText(position + Vector2.Up * 90f, "Item profano!", Color.FromHtml(profaneRarity.ColorHex), 24);
            }).CallDeferred();
        }

        if (_catalog.FindEssence(AscensionEssenceId) is { } ascension)
        {
            SpawnEssences(position, Enumerable.Repeat(ascension, ascensionEssenceCount));
        }
    }

    public void DropRiftBossEssences(Vector2 position)
    {
        SpawnEssences(position, _catalog.Essences.Where(essence => _random.NextSingle() < essence.RiftBossDropChance));
    }

    public void DropTreasure(Vector2 position, TreasureDrop treasure)
    {
        for (var itemIndex = 0; itemIndex < treasure.ItemCount; itemIndex++)
        {
            var offset = Vector2.FromAngle(Mathf.Tau * itemIndex / treasure.ItemCount) * BossRewardDistance;
            var item = _lootGenerator.Generate(
                treasure.Level,
                treasure.Quality,
                treasure.Difficulty.RarityBonus + treasure.ExtraRarityBonus,
                _currentSpecialty);
            Callable.From(() => SpawnItem(item, position + offset)).CallDeferred();
        }

        for (var essenceRoll = 0; essenceRoll < treasure.EssenceRolls; essenceRoll++)
        {
            DropEssences(position, treasure.Quality);
        }

        DropGem(position, treasure.Quality);
        var gold = _catalog.Economy.CalculateGold(treasure.Level, treasure.GoldMultiplier, _random);
        var goldPosition = position + CalculateScatter();
        Callable.From(() => SpawnGold(gold, goldPosition)).CallDeferred();
    }

    private void DropUnique(Boss boss, Vector2 position, float uniqueChanceBonus)
    {
        var bossUniques = _catalog.FindBossUniques(boss.Definition.Id);
        if (bossUniques.Count == 0 || _random.NextSingle() >= _catalog.UniqueRules.DropChance + uniqueChanceBonus)
        {
            return;
        }

        var definition = bossUniques[_random.Next(bossUniques.Count)];
        var item = _lootGenerator.Create(definition, _catalog.UniqueRarity, boss.Level);
        Callable.From(() =>
        {
            SpawnItem(item, position);
            _effects.ShowText(position + Vector2.Up * 60f, "Item único!", Color.FromHtml(_catalog.UniqueRarity.ColorHex), 24);
        }).CallDeferred();
    }

    private void DropBuildItem(Boss boss, Vector2 position)
    {
        var item = _lootGenerator.GenerateBossBuildItem(boss.Definition.Id, boss.Level, boss.Difficulty.RarityBonus);
        if (item is null)
        {
            return;
        }

        var itemPosition = position + Vector2.Down * ScatterDistance;
        var rarityColor = Color.FromHtml(_catalog.GetRarity(item.RarityId).ColorHex);
        Callable.From(() =>
        {
            SpawnItem(item, itemPosition);
            _effects.ShowText(itemPosition + Vector2.Down * 40f, "Item de build!", rarityColor, 20);
        }).CallDeferred();
    }

    private void GrantFragments(Boss boss)
    {
        if (_catalog.FindBossUniques(boss.Definition.Id).Count == 0)
        {
            return;
        }

        var difficultyIndex = _catalog.Difficulties.ToList().FindIndex(difficulty => difficulty.Id == boss.Difficulty.Id);
        if (difficultyIndex < 0)
        {
            difficultyIndex = _catalog.Difficulties.Count - 1;
        }

        var fragmentCount = _catalog.UniqueRules.CountFragments(difficultyIndex);
        var fragmentId = UniqueRules.CreateFragmentId(boss.Definition.Id);
        if (!_player.Character.BossFragments.TryAdd(fragmentId, fragmentCount))
        {
            return;
        }

        ShowCollected(_player, $"+{fragmentCount} fragmento(s) de {boss.Definition.Name}", _catalog.UniqueRarity.ColorHex);
    }

    public void DropNear(Player player, ItemInstance item)
    {
        CreateItemDrop(item, ChooseDropPosition(player)).ExpireAfter(DroppedItemLifetimeSeconds);
        WarnAboutDroppedItems(player);
    }

    public Vector2 ChooseDropPosition(Player player)
    {
        var distance = Mathf.Lerp(MinimumDropDistance, MaximumDropDistance, _random.NextSingle());
        return player.GlobalPosition + Vector2.FromAngle(_random.NextSingle() * Mathf.Tau) * distance;
    }

    public LootDrop PlaceSharedItem(int sharedId, ItemInstance item, Vector2 position)
    {
        var lootDrop = CreateItemDrop(item, position);
        lootDrop.SharedId = sharedId;
        return lootDrop;
    }

    public void CelebrateCollection(Player player, ItemInstance item)
    {
        var rarity = _catalog.GetRarity(item.RarityId);
        ShowCollected(player, _catalog.GetItem(item.DefinitionId).Name, rarity.ColorHex);
    }

    public IEnumerable<Pickup> FindCompanionPickups()
    {
        return GetChildren()
            .OfType<Pickup>()
            .Where(pickup => pickup.IsFetchedByCompanion && !pickup.IsQueuedForDeletion());
    }

    public List<Node> DetachPickups()
    {
        var pickups = GetChildren().Where(pickup => pickup is not LootDrop { SharedId: > 0 }).ToList();
        foreach (var pickup in pickups)
        {
            RemoveChild(pickup);
        }

        return pickups;
    }

    public void AttachPickups(IEnumerable<Node> pickups)
    {
        foreach (var pickup in pickups)
        {
            AddChild(pickup);
        }
    }

    public void Clear()
    {
        foreach (var pickup in GetChildren())
        {
            pickup.QueueFree();
        }
    }

    private void SpawnItem(ItemInstance item, Vector2 position)
    {
        var lootDrop = CreateItemDrop(item, position);
        ItemDropped?.Invoke(item, lootDrop.IsRevealed);
    }

    private LootDrop CreateItemDrop(ItemInstance item, Vector2 position)
    {
        var lootDrop = _lootDropScene.Instantiate<LootDrop>();
        lootDrop.Position = position;
        lootDrop.Initialize(item, _catalog);
        lootDrop.Clicked += () => _player.WalkTo(lootDrop, WalkReach, () => CollectItem(lootDrop, _player));
        AddChild(lootDrop);
        return lootDrop;
    }

    private LootDrop? FindNearestItem()
    {
        var playerPosition = _player.GlobalPosition;
        return GetChildren()
            .OfType<LootDrop>()
            .Where(lootDrop => !lootDrop.IsQueuedForDeletion() && lootDrop.IsRevealed)
            .Where(lootDrop => lootDrop.GlobalPosition.DistanceTo(playerPosition) <= InteractReach)
            .MinBy(lootDrop => lootDrop.GlobalPosition.DistanceSquaredTo(playerPosition));
    }

    private void DropEssences(Vector2 position, LootQuality quality)
    {
        SpawnEssences(position, _catalog.Essences.Where(essence => _random.NextSingle() < essence.GetDropChance(quality)));
    }

    private void SpawnEssences(Vector2 position, IEnumerable<EssenceDefinition> essences)
    {
        foreach (var essence in essences.ToList())
        {
            var essencePosition = position + CalculateScatter();
            Callable.From(() => SpawnEssence(essence, essencePosition)).CallDeferred();
        }
    }

    private void DropGem(Vector2 position, LootQuality quality)
    {
        if (_random.NextSingle() >= _catalog.GemRules.GetDropChance(quality))
        {
            return;
        }

        var gem = _lootGenerator.RollGem();
        var gemPosition = position + CalculateScatter();
        Callable.From(() => SpawnGem(gem, gemPosition)).CallDeferred();
    }

    private void SpawnGem(GemDefinition gem, Vector2 position)
    {
        var gemDrop = _essenceDropScene.Instantiate<EssenceDrop>();
        gemDrop.Position = position;
        gemDrop.Initialize(gem.IconPath, gem.ColorHex);
        gemDrop.PlayerTouched += player => CollectGem(gemDrop, gem, player);
        AddChild(gemDrop);
    }

    private void CollectGem(EssenceDrop gemDrop, GemDefinition gem, Player player)
    {
        if (!player.Character.TryCollectCurrency(gem.Id))
        {
            player.RaiseMessage($"Sem espaço para {gem.Name}");
            return;
        }

        ShowCollected(player, $"+1 {gem.Name}", gem.ColorHex);
        gemDrop.QueueFree();
        ItemCollected?.Invoke();
    }

    private void SpawnEssence(EssenceDefinition essence, Vector2 position)
    {
        var essenceDrop = _essenceDropScene.Instantiate<EssenceDrop>();
        essenceDrop.Position = position;
        essenceDrop.Initialize(essence);
        essenceDrop.PlayerTouched += player => CollectEssence(essenceDrop, essence, player);
        AddChild(essenceDrop);
    }

    private void SpawnPotion(PotionDefinition potion, Vector2 position)
    {
        var potionDrop = _potionDropScene.Instantiate<PotionDrop>();
        potionDrop.Position = position;
        potionDrop.Initialize(potion);
        potionDrop.PlayerTouched += player => CollectPotion(potionDrop, potion, player);
        AddChild(potionDrop);
    }

    private Vector2 CalculateScatter()
    {
        return Vector2.FromAngle(_random.NextSingle() * Mathf.Tau) * ScatterDistance;
    }

    private void SpawnGold(long amount, Vector2 position)
    {
        var goldDrop = _goldDropScene.Instantiate<GoldDrop>();
        goldDrop.Position = position;
        goldDrop.PlayerTouched += player => CollectGold(goldDrop, amount, player);
        AddChild(goldDrop);
    }

    private void CollectGold(GoldDrop goldDrop, long amount, Player player)
    {
        _wallet.Earn(amount);
        ShowCollected(player, $"+{amount:N0} ouro", GoldColorHex);
        goldDrop.QueueFree();
    }

    private void CollectItem(LootDrop lootDrop, Player player)
    {
        if (lootDrop.SharedId > 0)
        {
            SharedItemClaimed?.Invoke(lootDrop.SharedId);
            return;
        }

        var item = lootDrop.Item;
        if (!player.Character.TryCollect(item))
        {
            player.RaiseMessage("Mochila cheia");
            return;
        }

        CelebrateCollection(player, item);
        lootDrop.QueueFree();
        ItemCollected?.Invoke();
    }

    private void CollectPotion(PotionDrop potionDrop, PotionDefinition potion, Player player)
    {
        if (!player.Character.TryAddPotion(potion))
        {
            return;
        }

        ShowCollected(player, $"+1 {potion.Name}", potion.ColorHex);
        potionDrop.QueueFree();
    }

    private void CollectEssence(EssenceDrop essenceDrop, EssenceDefinition essence, Player player)
    {
        if (!player.Character.TryCollectCurrency(essence.Id))
        {
            player.RaiseMessage($"Sem espaço para {essence.Name}");
            return;
        }

        ShowCollected(player, $"+1 {essence.Name}", essence.ColorHex);
        essenceDrop.QueueFree();
        ItemCollected?.Invoke();
    }

    public void WarnAboutDroppedItems(Player player)
    {
        if (_hasWarnedAboutDroppedItems)
        {
            return;
        }

        _hasWarnedAboutDroppedItems = true;
        _effects.ShowText(player.GlobalPosition + Vector2.Up * 96f, DroppedItemWarning, Colors.White, 16);
    }

    private void ShowCollected(Player player, string text, string colorHex)
    {
        _effects.ShowText(player.GlobalPosition + Vector2.Up * 70f, text, Color.FromHtml(colorHex), 18);
    }
}
