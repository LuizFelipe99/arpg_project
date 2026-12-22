using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies;

public sealed class ZonePopulator(GameCatalog catalog, EnemyHorde horde, HazardField hazards, Random random)
{
    private const string TrainingDummyId = "training_dummy";
    private const int GroupSpokesmanIndex = 1;
    private const int PackRadius = 3;
    private const int GuardianDistance = 2;

    private DifficultyDefinition _difficulty = catalog.Difficulties[0];
    private bool _isTormented;

    public void Populate(Zone zone, DifficultyDefinition difficulty, bool isTormented = false)
    {
        _difficulty = difficulty;
        _isTormented = isTormented;
        switch (zone.Definition.Kind)
        {
            case ZoneKind.Town:
                PopulateTown(zone);
                return;
            case ZoneKind.Hunt:
                PopulateHunt(zone);
                return;
            case ZoneKind.Boss:
                SpawnBoss(zone);
                return;
        }
    }

    private void PopulateTown(Zone town)
    {
        SpawnTrainingDummy(town, town.Layout.TrainingCell!.Value);
        var group = new TrainingGroup();
        for (var dummyIndex = 0; dummyIndex < town.Layout.TrainingGroupCells.Count; dummyIndex++)
        {
            SpawnTrainingDummy(town, town.Layout.TrainingGroupCells[dummyIndex])
                .Join(group, dummyIndex == GroupSpokesmanIndex);
        }
    }

    private TrainingDummy SpawnTrainingDummy(Zone town, Vector2I cell)
    {
        return horde.SpawnTrainingDummy(CreateSpawn(town, TrainingDummyId, false, ZoneLayout.ToPosition(cell)));
    }

    private void PopulateHunt(Zone zone)
    {
        foreach (var packCell in zone.Layout.PackCells)
        {
            SpawnPack(zone, packCell);
        }

        SpawnEnemy(zone, zone.Layout.ExitCell!.Value + Vector2I.Down * GuardianDistance, true);
    }

    private void SpawnBoss(Zone zone)
    {
        var definition = zone.Definition;
        var damageRatio = _difficulty.DamageMultiplier
            * Enemy.CalculateDamageGrowth(_difficulty.GetLevel(definition))
            / Enemy.CalculateDamageGrowth(definition.Level);
        var traits = catalog.GetBoss(definition.Enemies[0].EnemyId).Strengthen(damageRatio) with { IsTormented = _isTormented };
        var boss = horde.SpawnBoss(CreateSpawn(zone, traits.EnemyId, false, zone.Layout.Bounds.GetCenter()));
        boss.Prepare(traits, hazards, zone.Layout, SpawnMinion, random);

        Enemy SpawnMinion(Vector2 position)
        {
            return horde.Spawn(CreateSpawn(zone, traits.MinionEnemyId, false, position));
        }
    }

    private void SpawnPack(Zone zone, Vector2I packCell)
    {
        var definition = zone.Definition;
        var packArea = new Rect2I(packCell, Vector2I.One).Grow(PackRadius);
        var packSize = random.Next(definition.MinimumPackSize, definition.MaximumPackSize + 1);
        var spawnCells = ZoneLayout.EnumerateCells(packArea)
            .Where(zone.Layout.IsWalkable)
            .OrderBy(_ => random.Next())
            .Take(packSize);
        foreach (var spawnCell in spawnCells)
        {
            SpawnEnemy(zone, spawnCell, random.NextSingle() < definition.EliteChance);
        }
    }

    private void SpawnEnemy(Zone zone, Vector2I cell, bool isElite)
    {
        var selectedEnemy = random.PickWeighted(zone.Definition.Enemies, enemy => enemy.Weight);
        horde.Spawn(CreateSpawn(zone, selectedEnemy.EnemyId, isElite, ZoneLayout.ToPosition(cell)));
    }

    private EnemySpawn CreateSpawn(Zone zone, string enemyId, bool isElite, Vector2 position)
    {
        return new EnemySpawn(
            catalog.GetEnemy(enemyId), _difficulty.GetLevel(zone.Definition), isElite, position, _difficulty);
    }
}
