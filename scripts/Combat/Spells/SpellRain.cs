using ArpgBase.Combat.Visuals;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public readonly record struct SpellRainSpec(
    int StrikeCount,
    float Duration,
    float StrikeRadius,
    ElementPalette Palette,
    SkillVisual Visual = SkillVisual.Default,
    Element Element = Element.Arcane);

public partial class SpellRain : Node2D
{
    private const float FallSeconds = 0.4f;
    private const float MeteorRadiusRatio = 0.15f;
    private const float MissileRadius = 8f;
    private const float ShadowOpacity = 0.4f;
    private const float TargetRingOpacity = 0.35f;

    private static readonly Vector2 FallOffset = new(150f, -360f);

    private readonly List<FallingStrike> _fallingStrikes = [];

    private SpellRainSpec _spec;
    private IEffectPainter _missile = null!;
    private Func<Vector2> _chooseTarget = null!;
    private Action<Vector2> _land = null!;
    private int _launchedCount;
    private float _elapsedSeconds;

    public void Initialize(SpellRainSpec spec, Func<Vector2> chooseTarget, Action<Vector2> land)
    {
        _spec = spec;
        _missile = SpellPainters.ForMissile(spec.Visual, spec.Element);
        _chooseTarget = chooseTarget;
        _land = land;
    }

    public override void _PhysicsProcess(double delta)
    {
        _elapsedSeconds += (float)delta;
        LaunchDueStrikes();
        LandFinishedStrikes();
        QueueRedraw();
        if (_launchedCount < _spec.StrikeCount || _fallingStrikes.Count > 0)
        {
            return;
        }

        QueueFree();
    }

    public override void _Draw()
    {
        foreach (var strike in _fallingStrikes)
        {
            DrawStrike(strike.Target, _elapsedSeconds - strike.LaunchedAt);
        }
    }

    private void DrawStrike(Vector2 target, float fallingSeconds)
    {
        var progress = Mathf.Min(1f, fallingSeconds / FallSeconds);
        var isMeteor = _spec is { Visual: SkillVisual.Default, Element: Element.Fire };
        var radius = isMeteor ? _spec.StrikeRadius * MeteorRadiusRatio : MissileRadius;
        SoftMeshes.DrawGlow(
            this, target, radius * Mathf.Lerp(1.2f, 3f, progress), new Color(0f, 0f, 0f, ShadowOpacity * progress));
        SoftMeshes.DrawRing(
            this, target, _spec.StrikeRadius, new Color(_spec.Palette.Main, TargetRingOpacity * progress));
        var frame = new Transform2D((-FallOffset).Angle(), target + FallOffset * (1f - progress * progress));
        DrawSetTransformMatrix(frame);
        _missile.Paint(this, new EffectMoment(radius, _spec.Palette, fallingSeconds) { Frame = frame });
        DrawSetTransform(Vector2.Zero);
    }

    private void LaunchDueStrikes()
    {
        while (_launchedCount < _spec.StrikeCount
            && _elapsedSeconds >= _spec.Duration * _launchedCount / _spec.StrikeCount)
        {
            _fallingStrikes.Add(new FallingStrike(_chooseTarget(), _elapsedSeconds));
            _launchedCount++;
        }
    }

    private void LandFinishedStrikes()
    {
        var landedStrikes = _fallingStrikes
            .Where(strike => _elapsedSeconds - strike.LaunchedAt >= FallSeconds)
            .ToList();
        foreach (var strike in landedStrikes)
        {
            _fallingStrikes.Remove(strike);
            _land(strike.Target);
        }
    }

    private readonly record struct FallingStrike(Vector2 Target, float LaunchedAt);
}
