using ArpgBase.Actions;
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
    private const float ScatterDistance = 34f;
    private const float BossRewardDistance = 110f;
    private const string GoldColorHex = "ffd466";
    private const float InteractReach = 70f;
    private const float WalkReach = 36f;
    private const float MinimumDropDistance = 40f;
    private const float MaximumDropDistance = 75f;
    private const double DroppedItemLifetimeSeconds = 600d;
    private const string EssenceDropScenePath = "res://scenes/EssenceDrop.tscn";
    private static string DroppedItemWarning => Localize("Itens no chão somem em 10 minutos, ao sair do mapa ou ao fechar o jogo");

    [Export] private PackedScene _lootDropScene = null!;
    [Export] private PackedScene _potionDropScene = null!;
    [Export] private PackedScene _goldDropScene = null!;
    [Export] private CombatEffects _effects = null!;

    private GameCatalog _catalog = null!;
    private IActionRunner _actions = null!;
    private AccountWallet _wallet = null!;
    private Random _random = null!;
    private Player _player = null!;
    private PackedScene _essenceDropScene = null!;
    private LootPlace _place = new(string.Empty, string.Empty, 1);
    private bool _hasWarnedAboutDroppedItems;

    public event Action? ItemCollected;
    public event Action<int>? SharedItemClaimed;
    public event Action<ItemInstance, bool>? ItemDropped;

    public void Initialize(
        GameCatalog catalog,
        IActionRunner actions,
        AccountWallet wallet,
        Random random,
        Player player)
    {
        _player = player;
        _catalog = catalog;
        _wallet = wallet;
        _random = random;
        _actions = actions;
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

    public void UseZone(ZoneDefinition zone, ZoneVisit visit)
    {
        _place = new LootPlace(zone.Id, visit.Difficulty.Id, visit.Difficulty.GetLevel(zone), visit.Rift);
    }

    public void DropFrom(Enemy enemy)
    {
        Collect(new KillLoot(_place, enemy.Definition.Id, enemy.IsElite, enemy is Boss), enemy.GlobalPosition);
    }

    public void DropBossReward(Boss boss)
    {
        Collect(new BossLoot(_place, boss.Definition.Id), boss.GlobalPosition);
    }

    public void DropRiftCompletion(Vector2 position, bool isInTime)
    {
        Collect(new RiftCompletionLoot(_place, isInTime), position);
    }

    public void DropRiftBossReward(Vector2 position)
    {
        Collect(new RiftBossLoot(_place), position);
    }

    public void DropTreasure(Vector2 position, TreasureDrop treasure)
    {
        Collect(
            new TreasureLoot(
                _place,
                treasure.ItemCount,
                treasure.Quality,
                treasure.GoldMultiplier,
                treasure.EssenceRolls,
                treasure.ExtraRarityBonus),
            position);
    }

    private void Collect(LootSource source, Vector2 position)
    {
        _actions.Collect(source, bundle =>
        {
            var landingPosition = source.Place == _place ? position : _player.GlobalPosition;
            Callable.From(() => Spawn(bundle, landingPosition)).CallDeferred();
        });
    }

    private void Spawn(LootBundle bundle, Vector2 position)
    {
        foreach (var lootItem in bundle.Items)
        {
            SpawnLootItem(lootItem, position);
        }

        foreach (var potionType in bundle.Potions)
        {
            SpawnPotion(_catalog.GetPotion(potionType), position + CalculateScatter());
        }

        foreach (var currencyId in bundle.CurrencyIds)
        {
            SpawnCurrency(currencyId, position + CalculateScatter());
        }

        foreach (var gold in bundle.Gold)
        {
            SpawnGold(gold, position + CalculateScatter());
        }

        ShowGrantedRewards(bundle);
    }

    private void SpawnLootItem(LootItem lootItem, Vector2 position)
    {
        var (item, highlight, spreadIndex, spreadCount) = lootItem;
        var rarityColor = Color.FromHtml(_catalog.GetRarity(item.RarityId).ColorHex);
        switch (highlight)
        {
            case LootHighlight.Unique:
                SpawnItem(item, position);
                _effects.ShowText(position + Vector2.Up * 60f, Localize("Item único!"), rarityColor, 24);
                return;
            case LootHighlight.Heroic:
                var heroicPosition = position + Vector2.Up * ScatterDistance;
                SpawnItem(item, heroicPosition);
                _effects.ShowText(heroicPosition + Vector2.Up * 60f, Localize("Item heroico!"), rarityColor, 28);
                return;
            case LootHighlight.Profane:
                SpawnItem(item, position);
                _effects.ShowText(position + Vector2.Up * 90f, Localize("Item profano!"), rarityColor, 24);
                return;
            case LootHighlight.Build:
                var buildPosition = position + Vector2.Down * ScatterDistance;
                SpawnItem(item, buildPosition);
                _effects.ShowText(buildPosition + Vector2.Down * 40f, Localize("Item de build!"), rarityColor, 20);
                return;
            default:
                SpawnItem(item, position + CalculateSpread(spreadIndex, spreadCount));
                return;
        }
    }

    private static Vector2 CalculateSpread(int spreadIndex, int spreadCount)
    {
        return spreadCount == 0
            ? Vector2.Zero
            : Vector2.FromAngle(Mathf.Tau * spreadIndex / spreadCount) * BossRewardDistance;
    }

    private void SpawnCurrency(string currencyId, Vector2 position)
    {
        if (_catalog.FindEssence(currencyId) is { } essence)
        {
            SpawnEssence(essence, position);
            return;
        }

        if (_catalog.FindGem(currencyId) is { } gem)
        {
            SpawnGem(gem, position);
        }
    }

    private void ShowGrantedRewards(LootBundle bundle)
    {
        if (bundle is { FragmentBossId: { } bossId, FragmentCount: > 0 })
        {
            ShowCollected(
                _player,
                Localize($"+{bundle.FragmentCount} fragmento(s) de {_catalog.GetEnemy(bossId).Name}"),
                _catalog.UniqueRarity.ColorHex);
        }

        if (bundle.TormentKeyBossId is { } keyBossId && _catalog.FindRiftBoss(keyBossId) is { } keyBoss)
        {
            var bossName = _catalog.GetEnemy(keyBoss.EnemyId).Name.Split(',')[0];
            _effects.ShowText(
                _player.GlobalPosition + Vector2.Up * 110f,
                Localize($"+1 Chave do Tormento: {bossName}"),
                Color.FromHtml(keyBoss.ColorHex),
                22);
        }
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
            player.RaiseMessage(Localize($"Limite de {gem.Name} atingido"));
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
        ShowCollected(player, Localize($"+{amount:N0} ouro"), GoldColorHex);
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
            player.RaiseMessage(Localize("Mochila cheia"));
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
            player.RaiseMessage(Localize($"Limite de {essence.Name} atingido"));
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
