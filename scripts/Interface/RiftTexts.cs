using ArpgBase.Rifts;

namespace ArpgBase.Interface;

public static class RiftTexts
{
    public static string FormatTime(float seconds)
    {
        var totalSeconds = (int)MathF.Ceiling(Math.Max(0f, seconds));
        return $"{totalSeconds / 60}:{totalSeconds % 60:00}";
    }

    public static string DescribeModifiers(IReadOnlyList<RiftModifierDefinition> modifiers)
    {
        return modifiers.Count == 0 ? string.Empty : string.Join("  •  ", modifiers.Select(modifier => modifier.Name));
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
            ? $"Guardião desperto: entre no portal  •  {clock}"
            : $"Progresso {run.Progress * 100f:0}%  •  {clock}";
    }
}
