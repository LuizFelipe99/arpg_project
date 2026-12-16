using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.World;

namespace ArpgBase.Players;

public sealed class WorldProgress
{
    private readonly GameCatalog _catalog;
    private readonly HashSet<string> _unlockedZoneKeys;
    private readonly HashSet<string> _clearedDifficultyIds;

    public WorldProgress(GameCatalog catalog, CharacterSave save)
    {
        _catalog = catalog;
        _unlockedZoneKeys = [.. save.UnlockedZoneIds];
        _clearedDifficultyIds = [.. save.ClearedDifficultyIds];
        Difficulty = catalog.GetDifficultyOrDefault(save.DifficultyId);
        HomeTownId = save.HomeTownId;
        RecoverHomeTown();
        if (HasPassedFinalLair())
        {
            _clearedDifficultyIds.Add(Difficulty.Id);
        }
    }

    public event Action? Changed;

    public DifficultyDefinition Difficulty { get; private set; }
    public string? HomeTownId { get; private set; }
    public IReadOnlyCollection<string> UnlockedZoneKeys => _unlockedZoneKeys;
    public IReadOnlyCollection<string> ClearedDifficultyIds => _clearedDifficultyIds;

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

    private string CreateKey(ZoneDefinition zone)
    {
        return FindPrevious(Difficulty) is null ? zone.Id : $"{Difficulty.Id}:{zone.Id}";
    }
}
