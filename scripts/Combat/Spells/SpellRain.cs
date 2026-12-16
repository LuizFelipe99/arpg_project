using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public readonly record struct SpellRainSpec(
    int StrikeCount,
    float Duration,
    float StrikeRadius,
    ElementPalette Palette,
    SkillVisual Visual = SkillVisual.Default,
    bool IsInfused = false);

public partial class SpellRain : Node2D
{
    private const float FallSeconds = 0.4f;
    private const float StoneRadiusRatio = 0.16f;
    private const float AxeSpinTurns = 2.5f;
    private const float AxeScale = 1.5f;
    private const float ArrowScale = 1.4f;
    private const float WispScale = 1.4f;
    private const float DropScale = 1.5f;

    private static readonly Vector2 FallOffset = new(150f, -360f);

    private readonly List<FallingStrike> _fallingStrikes = [];

    private SpellRainSpec _spec;
    private Func<Vector2> _chooseTarget = null!;
    private Action<Vector2> _land = null!;
    private int _launchedCount;
    private float _elapsedSeconds;

    public void Initialize(SpellRainSpec spec, Func<Vector2> chooseTarget, Action<Vector2> land)
    {
        _spec = spec;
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
            var progress = Mathf.Min(1f, (_elapsedSeconds - strike.LaunchedAt) / FallSeconds);
            var stonePosition = strike.Target + FallOffset * (1f - progress);
            var stoneRadius = _spec.StrikeRadius * StoneRadiusRatio;
            var trailDirection = FallOffset.Normalized();
            var trailSide = trailDirection.Orthogonal() * stoneRadius;
            DrawArc(strike.Target, _spec.StrikeRadius, 0f, Mathf.Tau, 32, new Color(_spec.Palette.Main, 0.35f * progress), 2f);
            if (DrawShapedStrike(stonePosition, trailDirection, progress))
            {
                continue;
            }

            DrawPolygon(
                [stonePosition + trailSide, stonePosition - trailSide, stonePosition + trailDirection * stoneRadius * 7f],
                [new Color(_spec.Palette.Main, 0.75f), new Color(_spec.Palette.Main, 0.75f), new Color(_spec.Palette.Edge, 0f)]);
            DrawCircle(stonePosition, stoneRadius * 1.2f, _spec.Palette.Edge);
            DrawCircle(stonePosition, stoneRadius * 0.85f, _spec.Palette.Main);
            DrawCircle(stonePosition, stoneRadius * 0.4f, _spec.Palette.Core);
        }
    }

    private bool DrawShapedStrike(Vector2 position, Vector2 trailDirection, float progress)
    {
        var fallAngle = (-trailDirection).Angle();
        switch (_spec.Visual)
        {
            case SkillVisual.Axe:
                DrawSetTransform(position, progress * AxeSpinTurns * Mathf.Tau, Vector2.One);
                WeaponPainter.PaintAxe(this, AxeScale);
                break;
            case SkillVisual.Arrow:
                DrawSetTransform(position, fallAngle, Vector2.One);
                ArrowPainter.Paint(this, ArrowScale, _spec.Palette, _spec.IsInfused);
                break;
            case SkillVisual.Soul:
                DrawSetTransform(position, fallAngle - Mathf.Pi / 2f, Vector2.One);
                WeaponPainter.PaintWisp(this, WispScale, _spec.Palette);
                break;
            case SkillVisual.Venom:
                DrawSetTransform(position, fallAngle - Mathf.Pi / 2f, Vector2.One);
                WeaponPainter.PaintDrop(this, DropScale, _spec.Palette);
                break;
            default:
                return false;
        }

        DrawSetTransform(Vector2.Zero);
        return true;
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
