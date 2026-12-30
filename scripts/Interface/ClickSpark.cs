using Godot;

namespace ArpgBase.Interface;

public partial class ClickSpark(Color color) : Node2D
{
    private const float Duration = 0.26f;
    private const float StartRadius = 3f;
    private const float EndRadius = 20f;
    private const float SparkLength = 6f;
    private const float RingRatio = 0.66f;
    private const float LineWidth = 2.2f;
    private const float ShadowWidth = 2f;
    private const float ShadowOpacity = 0.5f;
    private const int SparkCount = 6;

    private float _age;

    public ClickSpark() : this(Colors.White)
    {
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= Duration)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var progress = Mathf.Clamp(_age / Duration, 0f, 1f);
        var spread = 1f - Mathf.Pow(1f - progress, 3f);
        var radius = Mathf.Lerp(StartRadius, EndRadius, spread);
        var fade = 1f - progress * progress;
        DrawBurst(radius, new Color(Colors.Black, fade * ShadowOpacity), LineWidth + ShadowWidth);
        DrawBurst(radius, new Color(color, fade), LineWidth);
    }

    private void DrawBurst(float radius, Color lineColor, float width)
    {
        DrawArc(Vector2.Zero, radius * RingRatio, 0f, Mathf.Tau, 32, lineColor, width, true);
        for (var spark = 0; spark < SparkCount; spark++)
        {
            var direction = Vector2.FromAngle(Mathf.Tau * (spark + 0.5f) / SparkCount);
            DrawLine(direction * radius, direction * (radius + SparkLength), lineColor, width, true);
        }
    }
}
