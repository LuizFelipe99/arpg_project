using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Items;

public partial class LootSpawner : Node2D
{
    private const float ScatterDistance = 34f;
    private const float BossRewardDistance = 110f;

    [Export] private PackedScene _lootDropScene = null!;
    [Export] private PackedScene _potionDropScene = null!;
    [Export] private CombatEffects _effects = null!;

    private GameCatalog _catalog = null!;
    private LootGenerator _lootGenerator = null!;
    private Random _random = null!;

    public void Initialize(GameCatalog catalog, LootGenerator lootGenerator, Random random)
    {
        _catalog = catalog;
        _random = random;
        _lootGenerator = lootGenerator;
    }

    public void DropFrom(Enemy enemy)
    {
        var position = enemy.GlobalPosition;
        if (enemy.IsElite || _random.NextSingle() < enemy.Definition.DropChance)
        {
            var item = _lootGenerator.Generate(
                enemy.Level, enemy.IsElite ? LootQuality.Elite : LootQuality.Normal, enemy.Difficulty.RarityBonus);
            Callable.From(() => SpawnItem(item, position)).CallDeferred();
        }

        foreach (var potion in _catalog.Potions.Where(potion => _random.NextSingle() < potion.DropChance))
        {
            var scatter = Vector2.FromAngle(_random.NextSingle() * Mathf.Tau) * ScatterDistance;
            Callable.From(() => SpawnPotion(potion, position + scatter)).CallDeferred();
        }
    }

    public void DropBossReward(Boss boss)
    {
        var position = boss.GlobalPosition;
        var itemCount = boss.Traits.RewardCount;
        for (var itemIndex = 0; itemIndex < itemCount; itemIndex++)
        {
            var offset = Vector2.FromAngle(Mathf.Tau * itemIndex / itemCount) * BossRewardDistance;
            var item = _lootGenerator.Generate(boss.Level, LootQuality.Boss, boss.Difficulty.RarityBonus);
            Callable.From(() => SpawnItem(item, position + offset)).CallDeferred();
        }
    }

    public List<Node> DetachPickups()
    {
        var pickups = GetChildren().ToList();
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
        var lootDrop = _lootDropScene.Instantiate<LootDrop>();
        lootDrop.Position = position;
        lootDrop.Initialize(item, _catalog);
        lootDrop.PlayerTouched += player => CollectItem(lootDrop, item, player);
        AddChild(lootDrop);
    }

    private void SpawnPotion(PotionDefinition potion, Vector2 position)
    {
        var potionDrop = _potionDropScene.Instantiate<PotionDrop>();
        potionDrop.Position = position;
        potionDrop.Initialize(potion);
        potionDrop.PlayerTouched += player => CollectPotion(potionDrop, potion, player);
        AddChild(potionDrop);
    }

    private void CollectItem(LootDrop lootDrop, ItemInstance item, Player player)
    {
        if (!player.Character.TryCollect(item))
        {
            return;
        }

        var rarity = _catalog.GetRarity(item.RarityId);
        ShowCollected(player, _catalog.GetItem(item.DefinitionId).Name, rarity.ColorHex);
        lootDrop.QueueFree();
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

    private void ShowCollected(Player player, string text, string colorHex)
    {
        _effects.ShowText(player.GlobalPosition + Vector2.Up * 70f, text, Color.FromHtml(colorHex), 18);
    }
}
