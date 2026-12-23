using ArpgBase.Core;
using ArpgBase.Persistence;

namespace ArpgBase.Inspection;

public sealed class ProgressInspector(GameCatalog catalog)
{
    public string? FindProblem(CharacterSave save)
    {
        return FindDifficultyProblem(save) ?? FindZoneProblem(save) ?? FindRiftProblem(save);
    }

    private string? FindDifficultyProblem(CharacterSave save)
    {
        var clearedIds = save.ClearedDifficultyIds ?? [];
        var knownIds = catalog.Difficulties.Select(difficulty => difficulty.Id).ToList();
        if (clearedIds.FirstOrDefault(difficultyId => !knownIds.Contains(difficultyId)) is { } unknownId)
        {
            return $"dificuldade desconhecida {unknownId}";
        }

        var skippedId = knownIds.TakeWhile(clearedIds.Contains).Count() == clearedIds.Distinct().Count()
            ? null
            : clearedIds.Last();
        if (skippedId is not null)
        {
            return $"dificuldade {skippedId} vencida fora de ordem";
        }

        return IsDifficultyOpen(save.DifficultyId, clearedIds, knownIds) ? null : $"dificuldade {save.DifficultyId} fechada";
    }

    private string? FindZoneProblem(CharacterSave save)
    {
        var knownIds = catalog.Difficulties.Select(difficulty => difficulty.Id).ToList();
        foreach (var zoneKey in save.UnlockedZoneIds ?? [])
        {
            var separatorIndex = zoneKey.LastIndexOf(':');
            var difficultyId = separatorIndex < 0 ? knownIds[0] : zoneKey[..separatorIndex];
            if (catalog.FindZone(zoneKey[(separatorIndex + 1)..]) is null
                || !IsDifficultyOpen(difficultyId, save.ClearedDifficultyIds ?? [], knownIds))
            {
                return $"mapa {zoneKey} fora de ordem";
            }
        }

        return null;
    }

    private string? FindRiftProblem(CharacterSave save)
    {
        if (save.HighestRiftLevel <= 0)
        {
            return save.HighestRiftLevel < 0 ? "nível de Fenda negativo" : null;
        }

        if (save.ClearedDifficultyIds?.Contains(catalog.Rifts.RequiredDifficultyId) != true)
        {
            return "Fendas antes da dificuldade exigida";
        }

        var skippedBoss = catalog.RiftBosses.FirstOrDefault(boss =>
            save.HighestRiftLevel > boss.UnlockRiftLevel && save.DefeatedRiftBossIds?.Contains(boss.Id) != true);
        return skippedBoss is null ? null : $"Fenda {save.HighestRiftLevel} sem vencer {skippedBoss.Id}";
    }

    private static bool IsDifficultyOpen(string? difficultyId, List<string> clearedIds, List<string> knownIds)
    {
        var difficultyIndex = difficultyId is null ? 0 : knownIds.IndexOf(difficultyId);
        return difficultyIndex == 0 || (difficultyIndex > 0 && clearedIds.Contains(knownIds[difficultyIndex - 1]));
    }
}
