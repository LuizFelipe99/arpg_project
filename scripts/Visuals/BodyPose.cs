using Godot;

namespace ArpgBase.Visuals;

public readonly record struct BodyPose(Vector2 Shift, float Lean, Vector2 Stretch)
{
    public Vector2 Place(Vector2 restPosition) => Shift + (restPosition * Stretch.Y).Rotated(Lean);
}
