using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class TidalWaveHazard(Rect2 bounds, bool isMovingRight, float gapCenter, float damage) : IHazard
{
    private const float Speed = 300f;
    private const float Thickness = 46f;
    private const float GapHalfHeight = 92f;
    private const float FoamSpacing = 30f;

    private static readonly Color WaterColor = new(0.16f, 0.5f, 0.66f, 0.82f);
    private static readonly Color FoamColor = new(0.82f, 0.97f, 1f, 0.95f);

    private float _frontPosition = isMovingRight ? bounds.Position.X : bounds.End.X;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _frontPosition += (isMovingRight ? Speed : -Speed) * elapsedSeconds;
        field.HitPlayers(damage, 0f, player => IsSubmerged(player.GlobalPosition));
        return isMovingRight ? _frontPosition > bounds.End.X : _frontPosition < bounds.Position.X;
    }

    public void Draw(HazardField field)
    {
        DrawSegment(field, bounds.Position.Y, gapCenter - GapHalfHeight);
        DrawSegment(field, gapCenter + GapHalfHeight, bounds.End.Y);
        var guideEnd = isMovingRight ? bounds.End.X : bounds.Position.X;
        var guideArea = new Rect2(
            Mathf.Min(_frontPosition, guideEnd),
            gapCenter - GapHalfHeight,
            Mathf.Abs(guideEnd - _frontPosition),
            GapHalfHeight * 2f);
        field.DrawRect(guideArea, new Color(HazardField.SafeColor, 0.13f));
    }

    private bool IsSubmerged(Vector2 position)
    {
        var isInsideWall = Mathf.Abs(position.X - _frontPosition) <= Thickness / 2f;
        return isInsideWall && Mathf.Abs(position.Y - gapCenter) > GapHalfHeight;
    }

    private void DrawSegment(HazardField field, float top, float bottom)
    {
        if (bottom <= top)
        {
            return;
        }

        field.DrawRect(new Rect2(_frontPosition - Thickness / 2f, top, Thickness, bottom - top), WaterColor);
        var foamPosition = _frontPosition + (isMovingRight ? Thickness : -Thickness) / 2f;
        for (var foamHeight = top; foamHeight <= bottom; foamHeight += FoamSpacing)
        {
            field.DrawCircle(new Vector2(foamPosition, foamHeight), 11f, FoamColor);
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.TidalWave, [bounds.Position, bounds.Size], gapCenter, damage) with { Flag = isMovingRight };
}
