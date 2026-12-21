using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class CollapseHazard(IReadOnlyList<Vector2> safeCenters, float safeRadius, float stepSeconds, float damage)
    : IHazard
{
    private static readonly Color CollapseColor = new(0.18f, 0.04f, 0.26f);
    private static readonly Color NextSafeColor = new(0.75f, 0.92f, 1f);

    private float _elapsedSeconds;
    private int _resolvedSteps;

    private int CurrentStep => Math.Min(safeCenters.Count - 1, (int)(_elapsedSeconds / stepSeconds));

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        var finishedSteps = Math.Min(safeCenters.Count, (int)(_elapsedSeconds / stepSeconds));
        while (_resolvedSteps < finishedSteps)
        {
            Strike(field, safeCenters[_resolvedSteps]);
            _resolvedSteps++;
        }

        return _resolvedSteps >= safeCenters.Count;
    }

    private void Strike(HazardField field, Vector2 safeCenter)
    {
        field.Effects.EmitBurst(safeCenter, HazardField.SafeColor, 20, safeRadius * 2.5f);
        field.HitPlayers(damage, 0f, player => player.GlobalPosition.DistanceTo(safeCenter) > safeRadius);
    }

    public void Draw(HazardField field)
    {
        var step = CurrentStep;
        var stepProgress = Mathf.Clamp(_elapsedSeconds / stepSeconds - step, 0f, 1f);
        field.DrawRect(field.Layout.Bounds, new Color(CollapseColor, 0.25f + 0.35f * stepProgress));
        var safeCenter = safeCenters[step];
        field.DrawCircle(safeCenter, safeRadius, new Color(HazardField.SafeColor, 0.32f));
        field.DrawCircle(safeCenter, safeRadius * (1f - stepProgress), new Color(HazardField.SafeColor, 0.18f));
        field.DrawArc(safeCenter, safeRadius, 0f, Mathf.Tau, 56, HazardField.SafeColor, 5f);
        if (step + 1 >= safeCenters.Count)
        {
            return;
        }

        var nextCenter = safeCenters[step + 1];
        const int dashCount = 20;
        for (var dashIndex = 0; dashIndex < dashCount; dashIndex++)
        {
            var startAngle = Mathf.Tau * dashIndex / dashCount;
            field.DrawArc(nextCenter, safeRadius, startAngle, startAngle + Mathf.Tau / dashCount * 0.55f, 6, new Color(NextSafeColor, 0.7f), 3f);
        }

        field.DrawLine(safeCenter, nextCenter, new Color(NextSafeColor, 0.35f), 2f);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.Collapse, [.. safeCenters], safeRadius, stepSeconds, damage);
}
