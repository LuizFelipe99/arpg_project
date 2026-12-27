using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.World;

namespace ArpgBase.Core;

public sealed class StoryTeller(QuestRules rules, Character character, Action<string, StoryTone> narrate)
{
    private readonly HashSet<string> _describedZoneIds = [];
    private Boss? _greetedBoss;

    public void DescribeZone(ZoneDefinition zone)
    {
        if (IsNewHero())
        {
            foreach (var line in rules.Prologue)
            {
                narrate(line, StoryTone.Narration);
            }

            _describedZoneIds.Add(zone.Id);
            return;
        }

        if (_describedZoneIds.Add(zone.Id) && rules.ZoneLines.TryGetValue(zone.Id, out var zoneLine))
        {
            narrate(zoneLine, StoryTone.Place);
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
        narrate(memory.Text, StoryTone.Narration);
        narrate(
            Localize($"Memória guardada no Diário [J]: {memories.FoundIds.Count}/{memories.Memories.Count}"), StoryTone.Quest);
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
            narrate($"{boss.Definition.Name.Split(',')[0]}: “{choose(lines)}”", StoryTone.Speech);
        }
    }
}
