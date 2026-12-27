using ArpgBase.Core;

namespace ArpgBase.Contracts;

public sealed class ContractBoard(GameCatalog catalog)
{
    private const int SecondsPerMinute = 60;

    public IReadOnlyList<WeeklyContract> CreateWeek(int weekKey)
    {
        var rules = catalog.Contracts;
        var random = new Random(weekKey);
        return rules.Templates
            .OrderBy(_ => random.Next())
            .Take(rules.ContractsPerWeek)
            .Select(template => Create(template, random))
            .ToList();
    }

    private WeeklyContract Create(ContractTemplate template, Random random)
    {
        var amount = template.Amounts.Count > 0 ? template.Amounts[random.Next(template.Amounts.Count)] : 1;
        var option = template.Options.Count > 0 ? template.Options[random.Next(template.Options.Count)] : null;
        return new WeeklyContract(
            template.Id,
            template.Kind,
            template.Marks,
            amount,
            option,
            CountRequiredProgress(template.Kind, amount),
            Describe(template.Kind, amount, option));
    }

    private static int CountRequiredProgress(ContractKind kind, int amount)
    {
        return kind is ContractKind.OpenStrongboxes or ContractKind.KillElites or ContractKind.CompleteMechanics ? amount : 1;
    }

    private string Describe(ContractKind kind, int amount, string? option)
    {
        return kind switch
        {
            ContractKind.RiftWithoutDeath => Localize($"Vença uma Fenda nível {amount} ou mais sem ninguém morrer"),
            ContractKind.OpenStrongboxes => Localize($"Abra {amount} Strongbox do tipo {catalog.GetRarity(option!).Name} ou melhor"),
            ContractKind.RiftBossInTime =>
                Localize($"Derrote {FindBossName(option!)} na Fenda em menos de {amount / SecondsPerMinute}:{amount % SecondsPerMinute:00}"),
            ContractKind.LairOnDifficulty =>
                Localize($"Derrote o chefe do Ato {amount} na dificuldade {catalog.GetDifficultyOrDefault(option).Name}"),
            ContractKind.KillElites => Localize($"Derrote {amount} monstros elite"),
            ContractKind.CompleteMechanics => Localize($"Complete {amount} mecânicas de mapa"),
            _ => string.Empty
        };
    }

    private string FindBossName(string bossId)
    {
        return catalog.FindRiftBoss(bossId) is { } boss ? catalog.GetEnemy(boss.EnemyId).Name.Split(',')[0] : bossId;
    }
}
