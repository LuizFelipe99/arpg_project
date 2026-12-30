namespace ArpgBase.Online;

public sealed record GroundItem(
    int Id, int OwnerId, string PlaceKey, string SerializedItem, Godot.Vector2 Position, ulong ExpiresAtMs);
