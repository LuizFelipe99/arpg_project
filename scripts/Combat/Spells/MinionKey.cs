namespace ArpgBase.Combat.Spells;

public readonly record struct MinionKey(string DefinitionId, int Index)
{
    private const char Separator = ':';

    public static MinionKey? Parse(string text)
    {
        var parts = text.Split(Separator);
        return parts.Length == 2 && int.TryParse(parts[1], out var index) && index >= 0
            ? new MinionKey(parts[0], index)
            : null;
    }

    public override string ToString() => $"{DefinitionId}{Separator}{Index}";
}
