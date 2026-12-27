using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.World;

namespace ArpgBase.Core;

public sealed class StoryTeller(QuestRules rules, Character character, Action<StoryLine> narrate)
{
    private readonly HashSet<string> _describedZoneIds = [];
    private Boss? _greetedBoss;

    public void DescribeZone(ZoneDefinition zone)
    {
        if (IsNewHero())
        {
            foreach (var line in rules.Prologue)
            {
                narrate(new StoryLine(StoryTone.Narration, line));
            }

            _describedZoneIds.Add(zone.Id);
            return;
        }

        if (_describedZoneIds.Add(zone.Id) && rules.ZoneLines.TryGetValue(zone.Id, out var zoneLine))
        {
            narrate(new StoryLine(StoryTone.Place, zoneLine));
        }
    }

    public void ListenTo(Boss? boss)
    {
        if (boss is not { IsAwake: true, IsAlive: true } || boss == _greetedBoss)
        {
            return;
        }

        _greetedBoss = boss;
        Speak(boss, lines => lines.Awakening);
    }

    public void TellDefeat(Boss boss)
    {
        Speak(boss, lines => lines.Defeat);
    }

    public void TellMemory(MemoryDefinition memory, MemoryLog memories)
    {
        narrate(new StoryLine(StoryTone.Narration, memory.Text));
        narrate(new StoryLine(
            StoryTone.Quest,
            Localize($"{memories.FoundIds.Count} de {memories.Memories.Count} guardadas no Diário [J]"),
            Localize("Memória encontrada")));
    }

    private bool IsNewHero()
    {
        return _describedZoneIds.Count == 0
            && character is { Level: 1, Experience: 0f, Quests.IsUntouched: true };
    }

    private void Speak(Boss boss, Func<BossLines, string> choose)
    {
        if (rules.BossLines.TryGetValue(boss.Definition.Id, out var lines))
        {
            narrate(new StoryLine(StoryTone.Speech, $"“{choose(lines)}”", boss.Definition.Name.Split(',')[0]));
        }
    }
}
