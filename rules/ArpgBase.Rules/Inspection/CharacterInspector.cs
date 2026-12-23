using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Skills;

namespace ArpgBase.Inspection;

public sealed class CharacterInspector(GameCatalog catalog)
{
    public string? FindProblem(CharacterSave save)
    {
        if (save.Level is < 1 or > Character.MaximumLevel)
        {
            return $"nível {save.Level}";
        }

        if (catalog.Classes.All(characterClass => characterClass.Id != save.ClassId))
        {
            return $"classe desconhecida {save.ClassId}";
        }

        return FindPointProblem(save);
    }

    private string? FindPointProblem(CharacterSave save)
    {
        if (IsOverLimit(save.AttributePoints?.Values, AttributeAllocation.PointsPerLevel * save.Level))
        {
            return "pontos de atributo acima do nível";
        }

        if (IsOverLimit(save.SkillRanks?.Values, SkillBook.PointsPerLevel * save.Level))
        {
            return "pontos de magia acima do nível";
        }

        if (IsOverLimit(save.AugmentRanks?.Values, AugmentBook.PointsPerLevel * save.Level))
        {
            return "pontos de aprimoramento acima do nível";
        }

        if (save.ParagonLevel < 0 || save.ParagonLevel > catalog.Paragon.MaximumLevel)
        {
            return $"Paragon {save.ParagonLevel}";
        }

        if (save.ParagonLevel > 0 && save.Level < Character.MaximumLevel)
        {
            return "Paragon antes do nível máximo";
        }

        return IsOverLimit(save.ParagonRanks?.Values, catalog.Paragon.PointsPerLevel * save.ParagonLevel)
            ? "pontos de Paragon acima do nível"
            : null;
    }

    private static bool IsOverLimit(IReadOnlyCollection<int>? points, int limit)
    {
        return points is not null && (points.Any(rank => rank < 0) || points.Sum(rank => (long)rank) > limit);
    }
}
