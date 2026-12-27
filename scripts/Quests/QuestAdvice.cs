namespace ArpgBase.Quests;

public enum QuestLandmark
{
    None,
    Exit,
    Waypoint,
    Giver,
    RiftGate
}

public sealed record QuestStep(string Text, bool IsDone);

public sealed record QuestAdvice(string Text, QuestLandmark Landmark = QuestLandmark.None, string? ZoneId = null);
