namespace ArpgBase.Quests;

public sealed class MemoryLog
{
    private readonly HashSet<string> _foundIds;

    public MemoryLog(IReadOnlyList<MemoryDefinition> memories, IEnumerable<string>? foundIds)
    {
        Memories = memories;
        _foundIds = (foundIds ?? []).Where(foundId => memories.Any(memory => memory.ZoneId == foundId)).ToHashSet();
    }

    public event Action? Changed;

    public IReadOnlyList<MemoryDefinition> Memories { get; }
    public IReadOnlyCollection<string> FoundIds => _foundIds;

    public bool IsFound(MemoryDefinition memory) => _foundIds.Contains(memory.ZoneId);

    public void Find(MemoryDefinition memory)
    {
        if (_foundIds.Add(memory.ZoneId))
        {
            Changed?.Invoke();
        }
    }
}
