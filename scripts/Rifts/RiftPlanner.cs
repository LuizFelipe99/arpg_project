using ArpgBase.Core;
using ArpgBase.World;

namespace ArpgBase.Rifts;

public sealed class RiftPlanner(GameCatalog catalog)
{
    private RiftRules Rules => catalog.Rifts;
    private DifficultyDefinition BaseDifficulty => catalog.GetDifficultyOrDefault(Rules.RequiredDifficultyId);

    public RiftPlan Plan(RiftTicket ticket, int seed)
    {
        var random = new Random(seed);
        var huntZones = catalog.Zones.Where(zone => zone.Kind == ZoneKind.Hunt).ToList();
        var lairs = catalog.Zones.Where(zone => zone.Kind == ZoneKind.Boss).ToList();
        var baseMap = huntZones[random.Next(huntZones.Count)];
        var lair = lairs[random.Next(lairs.Count)];
        var enemies = PickEnemies(huntZones, random);
        var modifiers = Rules.Modifiers.OrderBy(_ => random.Next()).Take(Rules.CountModifiers(ticket.Level)).ToList();
        var zoneLevel = CalculateMonsterLevel(ticket.Level) - BaseDifficulty.LevelBonus;
        var eliteChanceMultiplier = modifiers.Aggregate(1f, (total, modifier) => total * modifier.EliteChanceMultiplier);
        var map = baseMap with
        {
            Id = RiftZones.MapId,
            Act = ticket.Act,
            Level = zoneLevel,
            NextZoneId = null,
            IsInitiallyUnlocked = false,
            PackCount = (int)MathF.Round(baseMap.PackCount * Rules.PackCountMultiplier),
            EliteChance = Math.Min(1f, (baseMap.EliteChance + Rules.EliteChanceBonus) * eliteChanceMultiplier),
            Enemies = enemies,
            Specialty = null
        };
        var arena = lair with
        {
            Id = RiftZones.ArenaId,
            Act = ticket.Act,
            Level = zoneLevel,
            NextZoneId = null,
            IsInitiallyUnlocked = false
        };
        return new RiftPlan(
            ticket,
            seed,
            map,
            arena,
            CreateDifficulty(ticket.Level, modifiers),
            modifiers,
            Rules.CountMechanics(ticket.Level),
            Rules.TimeLimitSeconds,
            Rules.DeathPenaltySeconds);
    }

    public RiftBossFight? PlanBossFight(RiftTicket ticket, int seed)
    {
        if (FindFightBoss(ticket) is not { } boss || catalog.FindZone(boss.BaseLairId) is not { } lair)
        {
            return null;
        }

        var fightLevel = FindFightLevel(ticket);

        var arena = lair with
        {
            Id = RiftZones.BossArenaId,
            Name = boss.ArenaName,
            Act = ticket.Act,
            Level = CalculateMonsterLevel(fightLevel) - BaseDifficulty.LevelBonus,
            NextZoneId = null,
            IsInitiallyUnlocked = false,
            TerrainId = boss.TerrainId,
            SceneryId = boss.SceneryId,
            AmbientColor = boss.AmbientColor,
            LightColor = boss.LightColor,
            EntranceTexturePath = null,
            Enemies = [new ZoneEnemy(boss.EnemyId, 1f)]
        };
        var difficulty = CreateDifficulty(fightLevel, []);
        return new RiftBossFight(ticket, seed, boss, arena, difficulty with { Name = DescribeFightName(ticket, difficulty) });
    }

    public DifficultyDefinition FindDifficulty(RiftTicket ticket, string zoneId)
    {
        return CreateDifficulty(RiftZones.IsBossArena(zoneId) ? FindFightLevel(ticket) : ticket.Level, []);
    }

    public int FindMonsterLevel(RiftTicket ticket, string zoneId)
    {
        return CalculateMonsterLevel(RiftZones.IsBossArena(zoneId) ? FindFightLevel(ticket) : ticket.Level);
    }

    private static string DescribeFightName(RiftTicket ticket, DifficultyDefinition difficulty)
    {
        return ticket.Mode switch
        {
            RiftFightMode.Torment => Localize("Tormento"),
            RiftFightMode.Final => Localize("Coração da Fenda"),
            _ => difficulty.Name
        };
    }

    public RiftBossDefinition? FindFightBoss(RiftTicket ticket)
    {
        return ticket.Mode == RiftFightMode.Final ? catalog.Torment.FinalBoss : catalog.FindRiftBossAtLevel(ticket.Level);
    }

    private int FindFightLevel(RiftTicket ticket)
    {
        return ticket.Mode switch
        {
            RiftFightMode.Torment => Math.Max(ticket.Level, catalog.Torment.FightRiftLevel),
            RiftFightMode.Final => catalog.Torment.FinalFightRiftLevel,
            _ => ticket.Level
        };
    }

    public RiftLevelPreview Preview(int level)
    {
        return new RiftLevelPreview(
            level,
            CalculateMonsterLevel(level),
            MathF.Pow(Rules.HealthGrowthPerLevel, level - 1) - 1f,
            MathF.Pow(Rules.DamageGrowthPerLevel, level - 1) - 1f,
            CalculateRarityBonus(level) - BaseDifficulty.RarityBonus,
            Rules.TimeLimitSeconds,
            Rules.CountModifiers(level),
            Rules.CountMechanics(level));
    }

    private List<ZoneEnemy> PickEnemies(IEnumerable<ZoneDefinition> huntZones, Random random)
    {
        return huntZones
            .SelectMany(zone => zone.Enemies)
            .Select(enemy => enemy.EnemyId)
            .Distinct()
            .OrderBy(enemyId => enemyId, StringComparer.Ordinal)
            .OrderBy(_ => random.Next())
            .Take(Rules.EnemyTypeCount)
            .Select(enemyId => new ZoneEnemy(enemyId, 1f))
            .ToList();
    }

    private DifficultyDefinition CreateDifficulty(int level, IReadOnlyList<RiftModifierDefinition> modifiers)
    {
        var baseDifficulty = BaseDifficulty;
        var healthMultiplier = modifiers.Aggregate(1f, (total, modifier) => total * modifier.MonsterHealthMultiplier);
        var damageMultiplier = modifiers.Aggregate(1f, (total, modifier) => total * modifier.MonsterDamageMultiplier);
        var speedMultiplier = modifiers.Aggregate(1f, (total, modifier) => total * modifier.MonsterSpeedMultiplier);
        var resistanceBonus = modifiers.Sum(modifier => modifier.ResistanceBonus);
        return baseDifficulty with
        {
            Id = RiftZones.DifficultyId,
            Name = Localize($"Fenda {level}"),
            ColorHex = Rules.ColorHex,
            HealthMultiplier = baseDifficulty.HealthMultiplier
                * MathF.Pow(Rules.HealthGrowthPerLevel, level - 1)
                * healthMultiplier,
            BossHealthMultiplier = baseDifficulty.BossHealthMultiplier
                * MathF.Pow(Rules.BossHealthGrowthPerLevel, level - 1)
                * healthMultiplier,
            DamageMultiplier = baseDifficulty.DamageMultiplier
                * MathF.Pow(Rules.DamageGrowthPerLevel, level - 1)
                * damageMultiplier,
            ExperienceMultiplier = baseDifficulty.ExperienceMultiplier
                * (1f + Rules.ExperienceBonusPerLevel * (level - 1)),
            RarityBonus = CalculateRarityBonus(level),
            ResistanceBonus = baseDifficulty.ResistanceBonus + resistanceBonus,
            MonsterSpeedMultiplier = speedMultiplier
        };
    }

    private float CalculateRarityBonus(int level)
    {
        return Math.Min(Rules.MaximumRarityBonus, BaseDifficulty.RarityBonus + Rules.RarityBonusPerLevel * level);
    }

    private int CalculateMonsterLevel(int level)
    {
        return Math.Min(Rules.MaximumMonsterLevel, Rules.MonsterLevel + Rules.MonsterLevelPerRiftLevel * (level - 1));
    }
}
