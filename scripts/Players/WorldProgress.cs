using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Rifts;
using ArpgBase.World;

namespace ArpgBase.Players;

public sealed class WorldProgress
{
    private readonly GameCatalog _catalog;
    private readonly HashSet<string> _unlockedZoneKeys;
    private readonly HashSet<string> _clearedDifficultyIds;
    private readonly HashSet<string> _unlockedMechanicIds;
    private readonly HashSet<string> _defeatedRiftBossIds;
    private readonly HashSet<string> _tormentVictoryIds;

    public WorldProgress(GameCatalog catalog, CharacterSave save)
    {
        _catalog = catalog;
        _unlockedZoneKeys = [.. save.UnlockedZoneIds];
        RecoverSkippedZones();
        _clearedDifficultyIds = [.. save.ClearedDifficultyIds];
        RecoverFinalTowns();
        Difficulty = catalog.GetDifficultyOrDefault(save.DifficultyId);
        HomeTownId = save.HomeTownId;
        RecoverHomeTown();
        if (HasPassedFinalLair())
        {
            _clearedDifficultyIds.Add(Difficulty.Id);
        }

        _unlockedMechanicIds = [.. save.UnlockedMapMechanicIds];
        RecoverMechanics();
        HighestRiftLevel = Math.Max(0, save.HighestRiftLevel);
        _defeatedRiftBossIds = [.. save.DefeatedRiftBossIds.Where(id => catalog.FindRiftBoss(id) is not null)];
        _tormentVictoryIds = [.. (save.TormentVictoryIds ?? []).Where(IsTormentBossId)];
    }

    public event Action? Changed;

    public DifficultyDefinition Difficulty { get; private set; }
    public string? HomeTownId { get; private set; }
    public IReadOnlyCollection<string> UnlockedZoneKeys => _unlockedZoneKeys;
    public IReadOnlyCollection<string> ClearedDifficultyIds => _clearedDifficultyIds;
    public IReadOnlyCollection<string> UnlockedMechanicIds => _unlockedMechanicIds;
    public int HighestRiftLevel { get; private set; }
    public bool HasUnlockedRifts => _clearedDifficultyIds.Contains(_catalog.Rifts.RequiredDifficultyId);
    public IReadOnlyCollection<string> DefeatedRiftBossIds => _defeatedRiftBossIds;
    public IReadOnlyCollection<string> TormentVictoryIds => _tormentVictoryIds;
    public int TormentSealCount => _catalog.RiftBosses.Count(boss => _tormentVictoryIds.Contains(boss.Id));
    public bool HasAllTormentSeals => TormentSealCount == _catalog.RiftBosses.Count;
    public bool HasReachedTorment => HighestRiftLevel >= _catalog.Torment.MinimumRiftLevel;
    public int HighestOpenableRiftLevel => Math.Min(HighestRiftLevel + 1, FindBlockingRiftBoss()?.UnlockRiftLevel ?? int.MaxValue);

    public RiftBossDefinition? FindBlockingRiftBoss()
    {
        return _catalog.RiftBosses.FirstOrDefault(boss =>
            boss.UnlockRiftLevel >= HighestRiftLevel && !HasDefeated(boss));
    }

    public bool HasDefeated(RiftBossDefinition boss) =>
        boss.IsFinal ? _tormentVictoryIds.Contains(boss.Id) : _defeatedRiftBossIds.Contains(boss.Id);

    public bool HasUnlocked(RiftBossDefinition boss) =>
        boss.IsFinal ? HasAllTormentSeals : HasUnlockedRifts && HighestRiftLevel >= boss.UnlockRiftLevel;

    public bool HasTormentSeal(RiftBossDefinition boss) => !boss.IsFinal && _tormentVictoryIds.Contains(boss.Id);

    public bool RecordTormentVictory(RiftBossDefinition boss)
    {
        if (!_tormentVictoryIds.Add(boss.Id))
        {
            return false;
        }

        Changed?.Invoke();
        return true;
    }

    private bool IsTormentBossId(string bossId)
    {
        return _catalog.FindRiftBoss(bossId) is not null || _catalog.Torment.FinalBoss.Id == bossId;
    }

    public bool RecordRiftBossVictory(RiftBossDefinition boss)
    {
        if (!HasUnlocked(boss) || !_defeatedRiftBossIds.Add(boss.Id))
        {
            return false;
        }

        Changed?.Invoke();
        return true;
    }

    public bool CanOpenRift(int level) => HasUnlockedRifts && level >= 1 && level <= HighestOpenableRiftLevel;

    public bool RecordRiftVictory(int level)
    {
        if (level <= HighestRiftLevel || level > HighestOpenableRiftLevel)
        {
            return false;
        }

        HighestRiftLevel = level;
        Changed?.Invoke();
        return true;
    }

    public bool HasUnlocked(DifficultyDefinition difficulty)
    {
        return FindPrevious(difficulty) is not { } previousDifficulty
            || _clearedDifficultyIds.Contains(previousDifficulty.Id);
    }

    public bool HasUnlocked(ZoneDefinition zone)
    {
        return zone.IsInitiallyUnlocked
            || _unlockedZoneKeys.Contains(CreateKey(zone))
            || _catalog.Zones.Any(town => town.IsTown && town.NextZoneId == zone.Id && HasUnlocked(town));
    }

    public bool HasReachedOnAnyDifficulty(string zoneId)
    {
        return _clearedDifficultyIds.Count > 0
            || _unlockedZoneKeys.Any(key => key == zoneId || key.EndsWith($":{zoneId}", StringComparison.Ordinal));
    }

    public bool HasCompletedAct(int act)
    {
        var lair = _catalog.Zones.FirstOrDefault(zone => zone.Kind == ZoneKind.Boss && zone.Act == act);
        if (lair is null)
        {
            return false;
        }

        return lair.NextZoneId is { } nextTownId
            ? HasReachedOnAnyDifficulty(nextTownId)
            : _clearedDifficultyIds.Count > 0;
    }

    public MapMechanicDefinition? UnlockMechanicOf(int act)
    {
        var mechanic = _catalog.MapMechanics.Mechanics.FirstOrDefault(candidate => candidate.Act == act);
        if (mechanic is null || !_unlockedMechanicIds.Add(mechanic.Id))
        {
            return null;
        }

        Changed?.Invoke();
        return mechanic;
    }

    public IEnumerable<MapMechanicDefinition> FindActiveMechanics(ZoneDefinition zone, DifficultyDefinition difficulty)
    {
        return _catalog.MapMechanics.Mechanics.Where(mechanic => mechanic.ZoneId == zone.Id
            && _unlockedMechanicIds.Contains(mechanic.Id)
            && IsAtLeast(difficulty, mechanic.MinimumDifficultyId));
    }

    public IEnumerable<MapMechanicDefinition> FindUnlockedMechanics(DifficultyDefinition difficulty)
    {
        return _catalog.MapMechanics.Mechanics.Where(mechanic => _unlockedMechanicIds.Contains(mechanic.Id)
            && IsAtLeast(difficulty, mechanic.MinimumDifficultyId));
    }

    public bool TryUnlock(ZoneDefinition zone)
    {
        if (HasUnlocked(zone))
        {
            return false;
        }

        _unlockedZoneKeys.Add(CreateKey(zone));
        Changed?.Invoke();
        return true;
    }

    public void SettleIn(ZoneDefinition town)
    {
        if (HomeTownId == town.Id)
        {
            return;
        }

        HomeTownId = town.Id;
        Changed?.Invoke();
    }

    public DifficultyDefinition? ClearDifficulty()
    {
        if (!_clearedDifficultyIds.Add(Difficulty.Id))
        {
            return null;
        }

        Changed?.Invoke();
        return _catalog.Difficulties.FirstOrDefault(difficulty => FindPrevious(difficulty) == Difficulty);
    }

    public ZoneDefinition SelectDifficulty(DifficultyDefinition difficulty)
    {
        Difficulty = difficulty;
        var farthestTown = _catalog.Zones.Last(zone => zone.IsTown && HasUnlocked(zone));
        HomeTownId = farthestTown.Id;
        Changed?.Invoke();
        return farthestTown;
    }

    public DifficultyDefinition? FindPrevious(DifficultyDefinition difficulty)
    {
        return _catalog.Difficulties.TakeWhile(candidate => candidate != difficulty).LastOrDefault();
    }

    private bool IsAtLeast(DifficultyDefinition difficulty, string? minimumDifficultyId)
    {
        if (minimumDifficultyId is null)
        {
            return true;
        }

        var difficultyIds = _catalog.Difficulties.Select(candidate => candidate.Id).ToList();
        return difficultyIds.IndexOf(difficulty.Id) >= difficultyIds.IndexOf(minimumDifficultyId);
    }

    private void RecoverMechanics()
    {
        foreach (var mechanic in _catalog.MapMechanics.Mechanics.Where(mechanic => HasCompletedAct(mechanic.Act)))
        {
            _unlockedMechanicIds.Add(mechanic.Id);
        }
    }

    private void RecoverSkippedZones()
    {
        foreach (var key in _unlockedZoneKeys.ToList())
        {
            var separatorIndex = key.LastIndexOf(':');
            var keyPrefix = key[..(separatorIndex + 1)];
            var zoneId = key[(separatorIndex + 1)..];
            UnlockZonesBefore(keyPrefix, zoneId);
        }
    }

    private void UnlockZonesBefore(string keyPrefix, string zoneId)
    {
        var previousZone = FindZoneBefore(zoneId);
        while (previousZone is { IsTown: false })
        {
            _unlockedZoneKeys.Add(keyPrefix + previousZone.Id);
            previousZone = FindZoneBefore(previousZone.Id);
        }
    }

    private ZoneDefinition? FindZoneBefore(string zoneId)
    {
        return _catalog.Zones.FirstOrDefault(zone => zone.NextZoneId == zoneId);
    }

    private void RecoverFinalTowns()
    {
        var finalTown = _catalog.GetTownOfAct(_catalog.FinalLair.Act);
        foreach (var difficulty in _catalog.Difficulties.Where(difficulty => _clearedDifficultyIds.Contains(difficulty.Id)))
        {
            _unlockedZoneKeys.Add(CreateKey(difficulty, finalTown));
        }
    }

    private void RecoverHomeTown()
    {
        var homeTown = _catalog.Zones.FirstOrDefault(zone => zone.IsTown && zone.Id == HomeTownId);
        if (homeTown is null || HasUnlocked(homeTown) || !HasReachedLairBefore(homeTown))
        {
            return;
        }

        _unlockedZoneKeys.Add(CreateKey(homeTown));
    }

    private bool HasReachedLairBefore(ZoneDefinition town)
    {
        return _catalog.Zones.Any(lair => lair.NextZoneId == town.Id
            && _catalog.Zones.Any(zone => zone.NextZoneId == lair.Id && HasUnlocked(zone)));
    }

    private bool HasPassedFinalLair()
    {
        return _catalog.FinalLair.NextZoneId is { } finalTownId
            && (HomeTownId == finalTownId || HasUnlocked(_catalog.GetZone(finalTownId)));
    }

    private string CreateKey(ZoneDefinition zone) => CreateKey(Difficulty, zone);

    private string CreateKey(DifficultyDefinition difficulty, ZoneDefinition zone)
    {
        return FindPrevious(difficulty) is null ? zone.Id : $"{difficulty.Id}:{zone.Id}";
    }
}
