using ArpgBase.Combat;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class MapMechanicDirector(
    GameCatalog catalog, EnemyHorde horde, HazardField hazards, LootSpawner lootSpawner, Random random)
{
    private const int SpawnDirectionCount = 8;

    public void Populate(Zone zone, WorldProgress progress, DifficultyDefinition difficulty)
    {
        foreach (var mechanic in progress.FindActiveMechanics(zone.Definition, difficulty))
        {
            Place(zone, mechanic, difficulty);
        }
    }

    public MapMechanicSite? Place(
        Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty, float? minimumDistanceRatio = null)
    {
        if (FindSiteCell(zone, minimumDistanceRatio ?? catalog.MapMechanics.MinimumDistanceRatio) is not { } cell)
        {
            return null;
        }

        switch (mechanic.Kind)
        {
            case MapMechanicKind.GuardedChest:
                return PlaceSite(zone, CreateGuardedChest(zone, mechanic, difficulty, cell), cell);
            case MapMechanicKind.Altar:
                return PlaceSite(zone, CreateAltar(mechanic), cell);
            case MapMechanicKind.MiniBoss:
                return PlaceSite(zone, CreateMiniBossLair(zone, mechanic, difficulty, cell), cell);
            case MapMechanicKind.TreasureMonster:
                return PlaceSite(zone, CreateTreasureMonsterTrail(zone, mechanic, difficulty, cell), cell);
            default:
                return null;
        }
    }

    private static MapMechanicSite PlaceSite(Zone zone, MapMechanicSite site, Vector2I cell)
    {
        zone.PlaceMechanic(site, cell);
        return site;
    }

    private Vector2I? FindSiteCell(Zone zone, float minimumDistanceRatio)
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
        var minimumDistance = farthestDistance * minimumDistanceRatio;
        var farCells = candidates.Where(candidate => candidate.Distance >= minimumDistance).ToList();
        return farCells[random.Next(farCells.Count)].Cell;
    }

    private GuardedChest CreateGuardedChest(
        Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty, Vector2I cell)
    {
        var rules = catalog.MapMechanics.GuardedChest;
        var level = difficulty.GetLevel(zone.Definition);
        var treasure = new TreasureDrop(
            level, difficulty, rules.RewardItemCount, rules.RewardQuality, rules.GoldMultiplier, rules.EssenceRolls);
        var chest = new GuardedChest();
        chest.Prepare(
            rules,
            Color.FromHtml(mechanic.ColorHex),
            waveIndex => SummonWave(zone, difficulty, cell, rules, waveIndex),
            position => lootSpawner.DropTreasure(position, treasure));
        return chest;
    }

    private Altar CreateAltar(MapMechanicDefinition mechanic)
    {
        var rules = catalog.MapMechanics.Altar;
        var altar = new Altar();
        altar.Prepare(rules.Offers[random.Next(rules.Offers.Count)], rules, Color.FromHtml(mechanic.ColorHex));
        return altar;
    }

    private MiniBossLair CreateMiniBossLair(
        Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty, Vector2I cell)
    {
        var rules = catalog.MapMechanics.MiniBoss;
        var level = difficulty.GetLevel(zone.Definition);
        var strongestEnemy = zone.Definition.Enemies
            .Select(enemy => catalog.GetEnemy(enemy.EnemyId))
            .MaxBy(enemy => enemy.Health)!;
        var spawn = new EnemySpawn(strongestEnemy, level, true, ZoneLayout.ToPosition(cell), difficulty);
        var miniBoss = horde.Spawn(spawn);
        miniBoss.Empower(rules.HealthMultiplier, rules.DamageMultiplier);
        var treasure = new TreasureDrop(
            level, difficulty, rules.RewardItemCount, rules.RewardQuality, rules.GoldMultiplier, rules.EssenceRolls);
        var lair = new MiniBossLair();
        lair.Prepare(
            rules,
            Color.FromHtml(mechanic.ColorHex),
            miniBoss,
            hazards,
            position => lootSpawner.DropTreasure(position, treasure));
        return lair;
    }

    private TreasureMonsterTrail CreateTreasureMonsterTrail(
        Zone zone, MapMechanicDefinition mechanic, DifficultyDefinition difficulty, Vector2I cell)
    {
        var rules = catalog.MapMechanics.TreasureMonster;
        var level = difficulty.GetLevel(zone.Definition);
        var fastestEnemy = zone.Definition.Enemies
            .Select(enemy => catalog.GetEnemy(enemy.EnemyId))
            .MaxBy(enemy => enemy.Speed)!;
        var spawn = new EnemySpawn(fastestEnemy, level, false, ZoneLayout.ToPosition(cell), difficulty);
        var monster = horde.Spawn(spawn);
        monster.Empower(rules.HealthMultiplier, 0f);
        monster.FleeSpeed = fastestEnemy.Speed * rules.FleeSpeedMultiplier;
        var treasure = new TreasureDrop(
            level, difficulty, rules.RewardItemCount, rules.RewardQuality, rules.GoldMultiplier, rules.EssenceRolls);
        var trail = new TreasureMonsterTrail();
        trail.Prepare(
            rules,
            Color.FromHtml(mechanic.ColorHex),
            monster,
            position => lootSpawner.DropTreasure(position, treasure),
            horde.Dismiss);
        return trail;
    }

    private List<Enemy> SummonWave(
        Zone zone, DifficultyDefinition difficulty, Vector2I origin, GuardedChestRules rules, int waveIndex)
    {
        var level = difficulty.GetLevel(zone.Definition);
        return FindWaveCells(zone.Layout, origin, rules)
            .Take(rules.CountEnemies(waveIndex))
            .Select(cell => horde.SpawnReinforcement(new EnemySpawn(
                catalog.GetEnemy(random.PickWeighted(zone.Definition.Enemies, enemy => enemy.Weight).EnemyId),
                level,
                random.NextSingle() < rules.EliteChance,
                ZoneLayout.ToPosition(cell),
                difficulty)))
            .ToList();
    }

    private List<Vector2I> FindWaveCells(ZoneLayout layout, Vector2I origin, GuardedChestRules rules)
    {
        var ringCells = ZoneLayout.EnumerateCells(new Rect2I(origin, Vector2I.One).Grow(rules.MaximumSpawnDistance))
            .Where(layout.IsWalkable)
            .Where(cell => cell.DistanceTo(origin) is var distance
                && distance >= rules.MinimumSpawnDistance
                && distance <= rules.MaximumSpawnDistance)
            .ToList();
        var halfArc = Mathf.DegToRad(rules.SpawnArcDegrees) / 2f;
        return Enumerable.Range(0, SpawnDirectionCount)
            .Select(directionIndex => Vector2.FromAngle(Mathf.Tau * directionIndex / SpawnDirectionCount))
            .Select(direction => ringCells
                .Where(cell => Mathf.Abs(direction.AngleTo(cell - origin)) <= halfArc)
                .OrderBy(_ => random.Next())
                .ToList())
            .MaxBy(cells => cells.Count) ?? [];
    }
}
