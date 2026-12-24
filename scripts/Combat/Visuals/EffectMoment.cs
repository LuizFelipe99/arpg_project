using Godot;

namespace ArpgBase.Combat.Visuals;

public readonly record struct EffectMoment(
    float Radius,
    ElementPalette Palette,
    float ElapsedSeconds,
    float Progress = 0f,
    float Angle = 0f,
    float Side = 1f)
{
    private const float GoldenAngle = 2.39996f;
    private const float GoldenRatio = 0.618f;

    public float ActiveSeconds { get; init; }

    public Transform2D Frame { get; init; } = Transform2D.Identity;

    public static float EaseOut(float ratio)
    {
        var remaining = 1f - Mathf.Clamp(ratio, 0f, 1f);
        return 1f - remaining * remaining * remaining;
    }

    public static float Overshoot(float ratio)
    {
        var remaining = Mathf.Clamp(ratio, 0f, 1f) - 1f;
        return 1f + 2.2f * remaining * remaining * remaining + 1.2f * remaining * remaining;
    }

    public static float Vary(int index) => Mathf.PosMod((index + 1) * GoldenRatio, 1f);

    public static Vector2 Scatter(int index, int count, float radius)
    {
        return Vector2.FromAngle(index * GoldenAngle) * radius * Mathf.Sqrt((index + 0.5f) / count);
    }

    public float Cycle(int index, float cyclesPerSecond)
    {
        return Mathf.PosMod(ElapsedSeconds * cyclesPerSecond + index * 0.37f, 1f);
    }

    public void Place(CanvasItem canvas, Vector2 position, float rotation, float scale)
    {
        canvas.DrawSetTransformMatrix(Frame * new Transform2D(rotation, Vector2.One * scale, 0f, position));
    }

    public void Release(CanvasItem canvas)
    {
        canvas.DrawSetTransformMatrix(Frame);
    }
}
