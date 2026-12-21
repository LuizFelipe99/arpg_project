using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class RewindHazard(float rewindSeconds, float blastDelay, float radius, float damage) : IHazard
{
    public static readonly Color TimeColor = new(0.95f, 0.78f, 0.36f);

    private readonly Dictionary<Player, Vector2> _marks = [];
    private float _elapsedSeconds;
    private bool _hasMarked;
    private bool _hasRewound;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        if (!_hasMarked)
        {
            Mark(field);
        }

        _elapsedSeconds += elapsedSeconds;
        if (!_hasRewound && _elapsedSeconds >= rewindSeconds)
        {
            Rewind(field);
        }

        if (_elapsedSeconds < rewindSeconds + blastDelay)
        {
            return false;
        }

        foreach (var mark in _marks.Values)
        {
            field.Effects.EmitBurst(mark, TimeColor, 20, radius * 2.5f);
        }

        field.HitPlayers(damage, 0f, player => _marks.Values.Any(mark => player.GlobalPosition.DistanceTo(mark) <= radius));
        return true;
    }

    private void Mark(HazardField field)
    {
        _hasMarked = true;
        foreach (var player in field.FindLivingPlayers())
        {
            _marks[player] = player.GlobalPosition;
        }
    }

    private void Rewind(HazardField field)
    {
        _hasRewound = true;
        foreach (var (player, mark) in _marks.Where(pair => pair.Key.IsAlive))
        {
            field.Effects.EmitBurst(player.GlobalPosition, TimeColor, 12, 180f);
            player.ReturnTo(mark);
        }
    }

    public void Draw(HazardField field)
    {
        foreach (var (player, mark) in _marks)
        {
            if (_hasRewound)
            {
                DrawBlastWarning(field, mark);
                continue;
            }

            DrawClock(field, mark, _elapsedSeconds / rewindSeconds);
            if (GodotObject.IsInstanceValid(player))
            {
                field.DrawLine(mark, player.GlobalPosition, new Color(TimeColor, 0.35f), 2f);
            }
        }
    }

    private void DrawClock(HazardField field, Vector2 center, float progress)
    {
        field.DrawCircle(center, radius, new Color(TimeColor, 0.1f));
        field.DrawArc(center, radius, 0f, Mathf.Tau, 48, new Color(TimeColor, 0.9f), 3f);
        for (var tickIndex = 0; tickIndex < 12; tickIndex++)
        {
            var direction = Vector2.FromAngle(Mathf.Tau * tickIndex / 12f);
            field.DrawLine(center + direction * radius * 0.82f, center + direction * radius * 0.95f, new Color(TimeColor, 0.8f), 2f);
        }

        var handAngle = -Mathf.Pi / 2f + Mathf.Tau * progress;
        field.DrawArc(center, radius * 0.6f, -Mathf.Pi / 2f, handAngle, 32, new Color(TimeColor, 0.45f), radius * 0.5f);
        field.DrawLine(center, center + Vector2.FromAngle(handAngle) * radius * 0.85f, TimeColor, 4f);
    }

    private void DrawBlastWarning(HazardField field, Vector2 center)
    {
        var progress = Mathf.Clamp((_elapsedSeconds - rewindSeconds) / blastDelay, 0f, 1f);
        field.DrawCircle(center, radius, new Color(HazardField.WarningColor, 0.18f));
        field.DrawCircle(center, radius * progress, new Color(HazardField.WarningColor, 0.35f));
        field.DrawArc(center, radius, 0f, Mathf.Tau, 48, new Color(HazardField.WarningColor, 0.95f), 3f);
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Rewind, [], rewindSeconds, blastDelay, radius, damage);
}
