using Godot;

namespace ArpgBase.World;

public sealed record MapBeacon(Interactable Landmark, Color Color)
{
    public bool IsShown => GodotObject.IsInstanceValid(Landmark) && Landmark is not MapMechanicSite { IsMarked: false };
}
