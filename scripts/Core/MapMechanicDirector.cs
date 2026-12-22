using ArpgBase.Combat;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Paragon;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class MapMechanicDirector(
    GameCatalog catalog,
    EnemyHorde horde,
    HazardField hazards,
    LootSpawner lootSpawner,
    Random random,
    Func<string, MechanicBoost> findBoost)
{
    public event Action<GuardedChest>? StrongboxPlaced;
    public event Action<Vector2, TreasureDrop>? TreasureGranted;
    public event Action<MapMechanicSite>? MechanicCompleted;

    public void Populate(Zone zone, WorldProgress progress, DifficultyDefinition difficulty)
    {
        if (zone.Definition.Kind != ZoneKind.Hunt)
        {
            return;
        }

        var fixedMechanics = progress.FindActiveMechanics(zone.Definition, difficulty).ToList();
        foreach (var mechanic in fixedMechanics)
        {
            Place(zone, mechanic, difficulty);
        }

        PlaceBonusMechanics(zone, progress.FindUnlockedMechanics(difficulty).Except(fixedMechanics), difficulty);
    }

    public void PlaceBonusMechanics(
        Zone zone, IEnumerable<MapMechanicDefinition> candidates, DifficultyDefinition difficulty)
    {
        foreach (var mechanic in candidates.Where(RollsBonusAppearance).ToList())
        {
            Place(zone, mechanic, difficulty);
        }
    }

    private bool RollsBonusAppearance(MapMechanicDefinition mechanic)
    {
        return random.NextSingle() < findBoost(mechanic.Id).SpawnChance;
    }

    public void Place(Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty)
    {
        if (FindSiteCell(zone) is not { } cell)
        {
            return;
        }

        var boost = findBoost(mechanic.Id);
        MapMechanicSite? site = mechanic.Kind switch
        {
            MapMechanicKind.GuardedChest => CreateGuardedChest(zone, mechanic, difficulty, cell, boost),
            MapMechanicKind.Altar => CreateAltar(mechanic, boost),
            MapMechanicKind.MiniBoss => CreateMiniBossLair(zone, mechanic, difficulty, cell, boost),
            MapMechanicKind.TreasureMonster => CreateTreasureMonsterTrail(zone, mechanic, difficulty, cell, boost),
            _ => null
        };
        if (site is null)
        {
            return;
        }

        site.Completed += completedSite => MechanicCompleted?.Invoke(completedSite);
        zone.PlaceMechanic(site, cell);
    }

    private Vector2I? FindSiteCell(Zone zone)
    {
        var layout = zone.Layout;
        var origins = new[] { layout.EntryCell, layout.WaypointCell ?? layout.EntryCell };
        var candidates = layout.PackCells
            .Where(cell => layout.ExitCell is not { } exitCell || cell.DistanceTo(exitCell) > 4f)
            .Where(cell => zone.Mechanics.All(site => ZoneLayout.ToCell(site.Position) != cell))
            .Select(cell => (Cell: cell, Distance: origins.Min(origin => cell.DistanceTo(origin))))
            .ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        var farthestDistance = candidates.Max(candidate => candidate.Distance);
        var minimumDistance = farthestDistance * catalog.MapMechanics.MinimumDistanceRatio;
        var farCells = candidates.Where(candidate => candidate.Distance >= minimumDistance).ToList();
        return farCells[random.Next(farCells.Count)].Cell;
    }

    private GuardedChest CreateGuardedChest(
        Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty, Vector2I cell, MechanicBoost boost)
    {
        var rules = catalog.MapMechanics.GuardedChest;
        var boostedRules = new MechanicBoostRules(boost, random);
        var tier = boostedRules.Apply(random.PickWeighted(rules.Tiers, candidate => boostedRules.WeighTier(rules, candidate)));
        var level = difficulty.GetLevel(zone.Definition);
        var treasure = new TreasureDrop(
            level, difficulty, tier.RewardItemCount, tier.RewardQuality, tier.GoldMultiplier, tier.EssenceRolls);
        var chest = new GuardedChest();
        chest.Prepare(
            rules,
            tier,
            catalog.GetRarity(tier.RarityId),
            Color.FromHtml(mechanic.ColorHex),
            waveIndex => SummonWave(zone, difficulty, cell, rules, tier, waveIndex),
            position => GrantTreasure(position, treasure),
            () => horde.IsMirroringAuthority);
        chest.Position = ZoneLayout.ToPosition(cell);
        StrongboxPlaced?.Invoke(chest);
        return chest;
    }

    private void GrantTreasure(Vector2 position, TreasureDrop treasure)
    {
        lootSpawner.DropTreasure(position, treasure);
        TreasureGranted?.Invoke(position, treasure);
    }

    private Altar CreateAltar(MapMechanicDefinition mechanic, MechanicBoost boost)
    {
        var boostedRules = new MechanicBoostRules(boost, random);
        var rules = boostedRules.Apply(catalog.MapMechanics.Altar);
        var altar = new Altar();
        altar.Prepare(
            boostedRules.Apply(rules.Offers[random.Next(rules.Offers.Count)]), rules, Color.FromHtml(mechanic.ColorHex));
        return altar;
    }

    private MiniBossLair CreateMiniBossLair(
        Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty, Vector2I cell, MechanicBoost boost)
    {
        var rules = new MechanicBoostRules(boost, random).Apply(catalog.MapMechanics.MiniBoss);
        var level = difficulty.GetLevel(zone.Definition);
        var strongestEnemy = zone.Definition.Enemies
            .Select(enemy => catalog.GetEnemy(enemy.EnemyId))
            .MaxBy(enemy => enemy.Health)!;
        var spawn = new EnemySpawn(strongestEnemy, level, true, ZoneLayout.ToPosition(cell), difficulty);
        var miniBoss = horde.Spawn(spawn);
        miniBoss.Empower(rules.HealthMultiplier, rules.DamageMultiplier);
        var treasure = new TreasureDrop(
            level, difficulty, rules.RewardItemCount, rules.RewardQuality, rules.GoldMultiplier, rules.EssenceRolls)
        {
            ExtraRarityBonus = boost.Rarity
        };
        var lair = new MiniBossLair();
        lair.Prepare(
            rules,
            Color.FromHtml(mechanic.ColorHex),
            miniBoss,
            hazards,
            position => GrantTreasure(position, treasure));
        return lair;
    }

    private TreasureMonsterTrail CreateTreasureMonsterTrail(
        Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty, Vector2I cell, MechanicBoost boost)
    {
        var rules = new MechanicBoostRules(boost, random).Apply(catalog.MapMechanics.TreasureMonster);
        var level = difficulty.GetLevel(zone.Definition);
        var fastestEnemy = zone.Definition.Enemies
            .Select(enemy => catalog.GetEnemy(enemy.EnemyId))
            .MaxBy(enemy => enemy.Speed)!;
        var spawn = new EnemySpawn(fastestEnemy, level, false, ZoneLayout.ToPosition(cell), difficulty);
        var monster = horde.Spawn(spawn);
        monster.Empower(rules.HealthMultiplier, 0f);
        monster.FleeSpeed = fastestEnemy.Speed * rules.FleeSpeedMultiplier;
        var treasure = new TreasureDrop(
            level, difficulty, rules.RewardItemCount, rules.RewardQuality, rules.GoldMultiplier, rules.EssenceRolls)
        {
            ExtraRarityBonus = boost.Rarity
        };
        var trail = new TreasureMonsterTrail();
        trail.Prepare(
            rules,
            Color.FromHtml(mechanic.ColorHex),
            monster,
            position => GrantTreasure(position, treasure),
            horde.Dismiss);
        return trail;
    }

    private List<Enemy> SummonWave(
        Zone zone,
        DifficultyDefinition difficulty,
        Vector2I origin,
        GuardedChestRules rules,
        StrongboxTier tier,
        int waveIndex)
    {
        var level = difficulty.GetLevel(zone.Definition);
        return FindEmergePositions(zone.Layout, ZoneLayout.ToPosition(origin), rules, tier.CountEnemies(waveIndex))
            .Select(position => horde.SpawnReinforcement(new EnemySpawn(
                catalog.GetEnemy(random.PickWeighted(zone.Definition.Enemies, enemy => enemy.Weight).EnemyId),
                level,
                random.NextSingle() < tier.EliteChance,
                position,
                difficulty)))
            .ToList();
    }

    private List<Vector2> FindEmergePositions(ZoneLayout layout, Vector2 chestPosition, GuardedChestRules rules, int count)
    {
        var startAngle = random.NextSingle() * Mathf.Tau;
        return Enumerable.Range(0, count)
            .Select(index => FindEmergePosition(layout, chestPosition, rules, startAngle + Mathf.Tau * index / Math.Max(1, count)))
            .ToList();
    }

    private Vector2 FindEmergePosition(ZoneLayout layout, Vector2 chestPosition, GuardedChestRules rules, float angle)
    {
        var radius = Mathf.Lerp(rules.EmergeRadiusMinimum, rules.EmergeRadiusMaximum, random.NextSingle()) * ZoneLayout.CellSize;
        var position = chestPosition + Vector2.FromAngle(angle) * radius;
        return layout.IsWalkable(ZoneLayout.ToCell(position)) ? position : chestPosition;
    }
}
