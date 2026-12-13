using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed record HazardMessage(HazardKind Kind, float[] Numbers, Vector2[] Points, Color Tint, bool Flag)
{
    public static HazardMessage Of(HazardKind kind, Vector2[] points, params float[] numbers)
    {
        return new HazardMessage(kind, numbers, points, Colors.White, false);
    }
}
