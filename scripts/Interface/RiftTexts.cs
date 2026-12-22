using ArpgBase.Rifts;

namespace ArpgBase.Interface;

public static class RiftTexts
{
    public static string FormatTime(float seconds)
    {
        var totalSeconds = (int)MathF.Ceiling(Math.Max(0f, seconds));
        return $"{totalSeconds / 60}:{totalSeconds % 60:00}";
    }

    public static string DescribeBossFight(RiftTicket ticket)
    {
        return ticket.Mode switch
        {
            RiftFightMode.Torment => $"chefe da Fenda nível {ticket.Level} no Tormento",
            RiftFightMode.Final => "chefe final das Fendas",
            _ => $"chefe da Fenda nível {ticket.Level}"
        };
    }

    public static string DescribeModifiers(IReadOnlyList<RiftModifierDefinition> modifiers)
    {
        return modifiers.Count == 0 ? string.Empty : string.Join("  •  ", modifiers.Select(modifier => modifier.Name));
    }

    public static string DescribeRemainingMonsters(RiftRun run)
    {
        if (run.Phase != RiftPhase.Hunting || run.RemainingMonsters is not { } remaining)
        {
            return string.Empty;
        }

        var count = remaining == 1 ? "Falta 1 monstro" : $"Faltam {remaining} monstros";
        var eliteHint = run.PointsPerElite > 1 ? $"  •  elite vale {run.PointsPerElite}" : string.Empty;
        return $"{count}{eliteHint}";
    }

    public static string DescribeStatus(RiftRun run)
    {
        if (run.IsCompleted)
        {
            return run.WasCompletedInTime
                ? $"Vencida em {FormatTime(run.ElapsedSeconds)}"
                : "Vencida fora do tempo";
        }

        var clock = run.IsOverTime ? "tempo esgotado" : FormatTime(run.RemainingSeconds);
        return run.Phase == RiftPhase.GuardianAwake
            ? $"Guardião desperto  •  {clock}"
            : $"Progresso {run.Progress * 100f:0}%  •  {clock}";
    }
}
