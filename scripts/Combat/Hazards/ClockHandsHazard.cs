using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class ClockHandsHazard(
    Vector2 center,
    float startAngle,
    float hourSpeed,
    float minuteSpeed,
    float durationSeconds,
    float tickDamage) : IHazard
{
    private const float WarningSeconds = 1.3f;
    private const float HourLength = 520f;
    private const float MinuteLength = 900f;
    private const float HandWidth = 44f;
    private const float TickSeconds = 0.35f;

    private float _elapsedSeconds;
    private float _secondsUntilTick;

    private float ActiveSeconds => Mathf.Max(0f, _elapsedSeconds - WarningSeconds);
    private float HourAngle => startAngle + hourSpeed * ActiveSeconds;
    private float MinuteAngle => startAngle + Mathf.Pi + minuteSpeed * ActiveSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < WarningSeconds)
        {
            return false;
        }

        _secondsUntilTick -= elapsedSeconds;
        if (_secondsUntilTick <= 0f)
        {
            _secondsUntilTick = TickSeconds;
            field.HitPlayers(tickDamage, 0f, player =>
                IsOnHand(player.GlobalPosition, HourAngle, HourLength) || IsOnHand(player.GlobalPosition, MinuteAngle, MinuteLength));
        }

        return ActiveSeconds >= durationSeconds;
    }

    private bool IsOnHand(Vector2 position, float angle, float length)
    {
        var direction = Vector2.FromAngle(angle);
        var along = (position - center).Dot(direction);
        if (along < 0f || along > length)
        {
            return false;
        }

        return (center + direction * along).DistanceTo(position) <= HandWidth / 2f;
    }

    public void Draw(HazardField field)
    {
        var isWarning = _elapsedSeconds < WarningSeconds;
        DrawHand(field, HourAngle, HourLength, isWarning);
        DrawHand(field, MinuteAngle, MinuteLength, isWarning);
        field.DrawCircle(center, 26f, new Color(RewindHazard.TimeColor, 0.9f));
    }

    private void DrawHand(HazardField field, float angle, float length, bool isWarning)
    {
        var end = center + Vector2.FromAngle(angle) * length;
        if (isWarning)
        {
            field.DrawLine(center, end, new Color(HazardField.WarningColor, 0.7f), 3f);
            return;
        }

        field.DrawLine(center, end, new Color(RewindHazard.TimeColor, 0.35f), HandWidth);
        field.DrawLine(center, end, new Color(RewindHazard.TimeColor, 0.95f), HandWidth * 0.3f);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.ClockHands, [center], startAngle, hourSpeed, minuteSpeed, durationSeconds, tickDamage);
}
