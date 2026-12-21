using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class ContagionHazard(float markSeconds, float puddleRadius, float puddleSeconds, float tickDamage) : IHazard
{
    private const float DropIntervalSeconds = 0.3f;
    private const float TickSeconds = 0.5f;
    private const float MinimumDropDistance = 30f;

    private static readonly Color ContagionColor = new(0.45f, 0.78f, 0.22f);

    private readonly List<(Vector2 Position, float DroppedAt)> _puddles = [];
    private float _elapsedSeconds;
    private float _secondsUntilDrop;
    private float _secondsUntilTick;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        _puddles.RemoveAll(puddle => _elapsedSeconds - puddle.DroppedAt >= puddleSeconds);
        DropPuddles(field, elapsedSeconds);
        HurtPlayersInPuddles(field, elapsedSeconds);
        return _elapsedSeconds >= markSeconds && _puddles.Count == 0;
    }

    private void DropPuddles(HazardField field, float elapsedSeconds)
    {
        _secondsUntilDrop -= elapsedSeconds;
        if (_elapsedSeconds >= markSeconds || _secondsUntilDrop > 0f)
        {
            return;
        }

        _secondsUntilDrop = DropIntervalSeconds;
        foreach (var player in field.FindLivingPlayers())
        {
            var isFarFromLast = _puddles.All(puddle => puddle.Position.DistanceTo(player.GlobalPosition) >= MinimumDropDistance);
            if (isFarFromLast)
            {
                _puddles.Add((player.GlobalPosition, _elapsedSeconds));
            }
        }
    }

    private void HurtPlayersInPuddles(HazardField field, float elapsedSeconds)
    {
        _secondsUntilTick -= elapsedSeconds;
        if (_secondsUntilTick > 0f)
        {
            return;
        }

        _secondsUntilTick = TickSeconds;
        var armedPuddles = _puddles.Where(puddle => _elapsedSeconds - puddle.DroppedAt > DropIntervalSeconds * 2f).ToList();
        field.HitPlayers(tickDamage, 0f, player => armedPuddles.Any(puddle => puddle.Position.DistanceTo(player.GlobalPosition) <= puddleRadius));
    }

    public void Draw(HazardField field)
    {
        foreach (var (position, droppedAt) in _puddles)
        {
            var fade = Mathf.Clamp((puddleSeconds - (_elapsedSeconds - droppedAt)) / 1f, 0f, 1f);
            field.DrawCircle(position, puddleRadius, new Color(ContagionColor, 0.32f * fade));
            field.DrawArc(position, puddleRadius, 0f, Mathf.Tau, 24, new Color(ContagionColor, 0.7f * fade), 2f);
        }

        if (_elapsedSeconds >= markSeconds)
        {
            return;
        }

        foreach (var player in field.FindLivingPlayers())
        {
            var pulse = 0.5f + 0.5f * Mathf.Sin(_elapsedSeconds * 8f);
            field.DrawArc(player.GlobalPosition, 30f + pulse * 4f, 0f, Mathf.Tau, 32, new Color(ContagionColor, 0.9f), 3f);
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.Contagion, [], markSeconds, puddleRadius, puddleSeconds, tickDamage);
}
