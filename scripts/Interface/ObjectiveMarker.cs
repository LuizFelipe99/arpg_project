using ArpgBase.Quests;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public sealed class ObjectiveMarker(QuestTrackerView tracker)
{
    public static readonly Color MarkerColor = new(1f, 0.82f, 0.25f);

    private Zone? _zone;

    public string? DestinationZoneId => tracker.Advice?.ZoneId;

    public void ShowZone(Zone zone)
    {
        _zone = zone;
    }

    public Vector2? FindPosition()
    {
        if (_zone is null || !tracker.Visible)
        {
            return null;
        }

        return FindLandmark(_zone, tracker.Advice?.Landmark ?? QuestLandmark.None) is { } landmark
            && GodotObject.IsInstanceValid(landmark)
            && !landmark.IsQueuedForDeletion()
                ? landmark.GlobalPosition
                : null;
    }

    private Node2D? FindLandmark(Zone zone, QuestLandmark landmark)
    {
        return landmark switch
        {
            QuestLandmark.Exit => zone.Exit,
            QuestLandmark.Waypoint => zone.Waypoint,
            QuestLandmark.RiftGate => zone.RiftPortals.FirstOrDefault(),
            QuestLandmark.Giver => zone.Villagers.FirstOrDefault(villager => villager.PersonName == tracker.CurrentQuest?.Giver),
            _ => null
        };
    }
}
