using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class HourglassHazard(Vector2 center, int stepCount, float warningSeconds, float activeSeconds, float tickDamage)
    : IHazard
{
    private const float TickSeconds = 0.4f;
    private const float SandSlow = 0.5f;

    private static readonly Color SandColor = new(0.86f, 0.7f, 0.4f);

    private float _elapsedSeconds;
    private float _secondsUntilTick;

    private float StepSeconds => warningSeconds + activeSeconds;
    private int CurrentStep => Math.Min(stepCount - 1, (int)(_elapsedSeconds / StepSeconds));
    private float StepTime => _elapsedSeconds - CurrentStep * StepSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds >= stepCount * StepSeconds)
        {
            return true;
        }

        if (StepTime < warningSeconds)
        {
            return false;
        }

        _secondsUntilTick -= elapsedSeconds;
        if (_secondsUntilTick > 0f)
        {
            return false;
        }

        _secondsUntilTick = TickSeconds;
        var step = CurrentStep;
        field.HitPlayers(tickDamage, SandSlow, player => IsSandQuadrant(QuadrantOf(player.GlobalPosition), step));
        return false;
    }

    private int QuadrantOf(Vector2 position)
    {
        return (position.X >= center.X ? 1 : 0) + (position.Y >= center.Y ? 2 : 0);
    }

    private static bool IsSandQuadrant(int quadrant, int step)
    {
        var isFirstDiagonal = quadrant is 0 or 3;
        return step % 2 == 0 ? isFirstDiagonal : !isFirstDiagonal;
    }

    public void Draw(HazardField field)
    {
        var bounds = field.Layout.Bounds;
        var step = CurrentStep;
        var isWarning = StepTime < warningSeconds;
        for (var quadrant = 0; quadrant < 4; quadrant++)
        {
            if (!IsSandQuadrant(quadrant, step))
            {
                continue;
            }

            var area = QuadrantArea(bounds, quadrant);
            if (isWarning)
            {
                field.DrawRect(area, new Color(SandColor, 0.1f + 0.12f * (StepTime / warningSeconds)));
                field.DrawRect(area, new Color(SandColor, 0.85f), false, 4f);
                continue;
            }

            field.DrawRect(area, new Color(SandColor, 0.38f));
            DrawSandStreaks(field, area);
        }

        field.DrawLine(new Vector2(center.X, bounds.Position.Y), new Vector2(center.X, bounds.End.Y), new Color(SandColor, 0.6f), 3f);
        field.DrawLine(new Vector2(bounds.Position.X, center.Y), new Vector2(bounds.End.X, center.Y), new Color(SandColor, 0.6f), 3f);
    }

    private Rect2 QuadrantArea(Rect2 bounds, int quadrant)
    {
        var left = quadrant % 2 == 0 ? bounds.Position.X : center.X;
        var right = quadrant % 2 == 0 ? center.X : bounds.End.X;
        var top = quadrant < 2 ? bounds.Position.Y : center.Y;
        var bottom = quadrant < 2 ? center.Y : bounds.End.Y;
        return new Rect2(left, top, right - left, bottom - top);
    }

    private void DrawSandStreaks(HazardField field, Rect2 area)
    {
        const float spacing = 90f;
        var offset = (_elapsedSeconds * 120f) % spacing;
        for (var x = area.Position.X + 20f; x < area.End.X; x += spacing)
        {
            for (var y = area.Position.Y - spacing + offset; y < area.End.Y; y += spacing)
            {
                if (y < area.Position.Y)
                {
                    continue;
                }

                field.DrawLine(new Vector2(x, y), new Vector2(x, Mathf.Min(area.End.Y, y + 26f)), new Color(SandColor, 0.6f), 2f);
            }
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.Hourglass, [center], stepCount, warningSeconds, activeSeconds, tickDamage);
}
