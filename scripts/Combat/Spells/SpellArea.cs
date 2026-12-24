using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public readonly record struct SpellAreaSpec(
    SkillKind Kind,
    float Radius,
    int PulseCount,
    float PulseInterval,
    ElementPalette Palette,
    float TravelSpeed,
    bool IsPhysical,
    bool IsSustained = false,
    SkillVisual Visual = SkillVisual.Default);

public partial class SpellArea : Node2D
{
    private const float FadeInSeconds = 0.25f;
    private const float FadeOutSeconds = 0.5f;
    private const int FlameCount = 18;
    private const float SeekSpeed = 95f;
    private const int BladeCount = 6;
    private const float BladeTurnSpeed = 1.7f;
    private const float AuraTurnSpeed = 0.8f;
    private const float MinimumFlameSize = 0.05f;
    private const float GoldenAngle = 2.39996f;
    private const float WhirlTurnSpeed = 7.9f;
    private const int GustSteps = 12;
    private const float GustSweep = 2.3f;
    private const float GustOpacity = 0.34f;
    private const float GustHeadSharpness = 5f;
    private const float OuterGustOffset = 0.5f;
    private const float BladeFollowRatio = 0.5f;
    private const int WhirlAxeCount = 2;
    private const float WhirlAxeScale = 1.6f;

    private static readonly Vector2[] BladeOutline =
    [
        new(-8f, -22f), new(6f, -18f), new(14f, 0f), new(6f, 18f), new(-8f, 22f), new(0f, 0f)
    ];

    private static readonly Vector2[] SpikeOutline = [new(0f, -34f), new(9f, -8f), new(12f, 6f), new(-12f, 6f), new(-8f, -12f)];

    private static readonly Vector2[] FlameOutline =
    [
        new(0f, -44f), new(6f, -28f), new(15f, -14f), new(14f, 0f), new(7f, 8f),
        new(-7f, 8f), new(-14f, 0f), new(-13f, -13f), new(-7f, -20f)
    ];

    private SpellAreaSpec _spec;
    private Node2D? _followedNode;
    private Vector2 _followOffset;
    private Vector2? _destination;
    private Func<Vector2, Vector2?>? _findPrey;
    private Func<float?>? _findWhirlAngle;
    private float _whirlAngle;
    private int _pulsesDone;
    private float _activeSeconds;
    private float _elapsedSeconds;

    public event Action<Vector2>? Pulsed;
    public event Action<Vector2>? Finished;

    private float Duration => _spec.PulseCount * _spec.PulseInterval;

    private bool IsWhirlwind => _spec.Kind == SkillKind.Aura && _spec.Visual == SkillVisual.Axe;

    public void Initialize(SpellAreaSpec spec)
    {
        _spec = spec;
    }

    public void Follow(Node2D node, Vector2 offset)
    {
        _followedNode = node;
        _followOffset = offset;
        Position = node.GlobalPosition + offset;
    }

    public void TurnWith(Func<float?> findWhirlAngle)
    {
        _findWhirlAngle = findWhirlAngle;
        _whirlAngle = findWhirlAngle() ?? 0f;
    }

    public void Travel(Vector2 origin, Vector2 destination)
    {
        Position = origin;
        _destination = destination;
    }

    public void Seek(Func<Vector2, Vector2?> findPrey)
    {
        _findPrey = findPrey;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (HasLostFollowedNode())
        {
            QueueFree();
            return;
        }

        var elapsedSeconds = (float)delta;
        _elapsedSeconds += elapsedSeconds;
        Turn(elapsedSeconds);
        QueueRedraw();
        Move(elapsedSeconds);
        if (_destination is not null)
        {
            return;
        }

        _activeSeconds += elapsedSeconds;
        ReleaseDuePulses();
        if (_activeSeconds < Duration)
        {
            return;
        }

        Finished?.Invoke(GlobalPosition);
        QueueFree();
    }

    public override void _Draw()
    {
        var opacity = _spec.IsSustained
            ? 1f
            : Mathf.Min(
                Mathf.Min(1f, _elapsedSeconds / FadeInSeconds),
                Mathf.Min(1f, (Duration - _activeSeconds) / FadeOutSeconds));
        if (IsWhirlwind)
        {
            DrawWhirlwind(opacity);
            return;
        }

        if (_destination is null)
        {
            DrawCircle(Vector2.Zero, _spec.Radius, new Color(_spec.Palette.Edge, 0.2f * opacity));
            DrawArc(Vector2.Zero, _spec.Radius, 0f, Mathf.Tau, 48, new Color(_spec.Palette.Main, 0.4f * opacity), 2f);
        }

        if (_spec.Kind == SkillKind.Orb)
        {
            DrawOrb(opacity);
            return;
        }

        if (_spec.IsPhysical)
        {
            DrawSteel(opacity);
            return;
        }

        DrawFlames(opacity);
    }

    private bool HasLostFollowedNode()
    {
        return _followedNode is not null && !IsInstanceValid(_followedNode);
    }

    private void Turn(float elapsedSeconds)
    {
        if (_findWhirlAngle?.Invoke() is not { } whirlAngle)
        {
            _whirlAngle += (IsWhirlwind ? WhirlTurnSpeed : BladeTurnSpeed / BladeFollowRatio) * elapsedSeconds;
            return;
        }

        _whirlAngle = whirlAngle;
    }

    private void Move(float elapsedSeconds)
    {
        if (_followedNode is not null)
        {
            Position = _followedNode.GlobalPosition + _followOffset;
            return;
        }

        if (_findPrey?.Invoke(Position) is { } preyPosition)
        {
            Position = Position.MoveToward(preyPosition, SeekSpeed * elapsedSeconds);
            return;
        }

        if (_destination is not { } destination)
        {
            return;
        }

        Position = Position.MoveToward(destination, _spec.TravelSpeed * elapsedSeconds);
        if (Position.IsEqualApprox(destination))
        {
            _destination = null;
        }
    }

    private void ReleaseDuePulses()
    {
        while (_pulsesDone < _spec.PulseCount && _activeSeconds >= _pulsesDone * _spec.PulseInterval)
        {
            _pulsesDone++;
            Pulsed?.Invoke(GlobalPosition);
        }
    }

    private void DrawWhirlwind(float opacity)
    {
        for (var axeIndex = 0; axeIndex < WhirlAxeCount; axeIndex++)
        {
            var orbitAngle = _whirlAngle + Mathf.Tau * (axeIndex + 0.5f) / WhirlAxeCount;
            DrawGust(orbitAngle, 0.42f, 0.72f, _spec.Palette.Core, opacity);
            DrawGust(orbitAngle - OuterGustOffset, 0.82f, 0.96f, _spec.Palette.Main, opacity * 0.7f);
            DrawSetTransform(
                Vector2.FromAngle(orbitAngle) * _spec.Radius * 0.55f, orbitAngle + Mathf.Pi / 2f, Vector2.One);
            WeaponPainter.PaintAxe(this, WhirlAxeScale);
            DrawSetTransform(Vector2.Zero);
        }
    }

    private void DrawGust(float headAngle, float innerRatio, float outerRatio, Color color, float opacity)
    {
        var middle = (innerRatio + outerRatio) / 2f * _spec.Radius;
        var halfWidth = (outerRatio - innerRatio) / 2f * _spec.Radius;
        for (var stepIndex = 0; stepIndex < GustSteps; stepIndex++)
        {
            var startFade = 1f - (float)stepIndex / GustSteps;
            var endFade = 1f - (stepIndex + 1f) / GustSteps;
            var startWidth = halfWidth * TaperGust(startFade);
            var endWidth = halfWidth * TaperGust(endFade);
            var start = Vector2.FromAngle(headAngle - GustSweep * (1f - startFade));
            var end = Vector2.FromAngle(headAngle - GustSweep * (1f - endFade));
            var startColor = new Color(color, GustOpacity * startFade * opacity);
            var endColor = new Color(color, GustOpacity * endFade * opacity);
            DrawPrimitive(
                [
                    start * (middle + startWidth),
                    end * (middle + endWidth),
                    end * (middle - endWidth),
                    start * (middle - startWidth)
                ],
                [startColor, endColor, endColor, startColor],
                []);
        }
    }

    private static float TaperGust(float fade)
    {
        return fade * Mathf.Min(1f, (1f - fade) * GustHeadSharpness);
    }

    private void DrawOrb(float opacity)
    {
        var coreRadius = 24f + 2f * Mathf.Sin(_elapsedSeconds * 5f);
        DrawCircle(Vector2.Zero, coreRadius * 2f, new Color(_spec.Palette.Main, 0.16f * opacity));
        DrawCircle(Vector2.Zero, coreRadius * 1.4f, new Color(_spec.Palette.Edge, 0.75f * opacity));
        DrawCircle(Vector2.Zero, coreRadius, new Color(_spec.Palette.Main, 0.95f * opacity));
        DrawCircle(Vector2.Zero, coreRadius * 0.55f, new Color(_spec.Palette.Core, opacity));
    }

    private void DrawSteel(float opacity)
    {
        var isOrbiting = _spec.Kind == SkillKind.Aura;
        var pieceCount = isOrbiting ? BladeCount : FlameCount;
        for (var pieceIndex = 0; pieceIndex < pieceCount; pieceIndex++)
        {
            var orbitAngle = Mathf.Tau * pieceIndex / pieceCount + _whirlAngle * BladeFollowRatio;
            var position = isOrbiting
                ? Vector2.FromAngle(orbitAngle) * _spec.Radius * 0.8f
                : FindFlamePosition(pieceIndex);
            var rise = Mathf.Sin(Mathf.PosMod(_elapsedSeconds * 1.2f + pieceIndex * 0.37f, 1f) * Mathf.Pi);
            var outline = isOrbiting ? BladeOutline : SpikeOutline;
            DrawPiece(outline, position, isOrbiting ? orbitAngle : 0f, isOrbiting ? 1f : rise, opacity);
        }
    }

    private void DrawPiece(Vector2[] outline, Vector2 position, float rotation, float size, float opacity)
    {
        if (size < MinimumFlameSize)
        {
            return;
        }

        PolygonMeshCache.Draw(this, outline, position, rotation, size * 1.2f, new Color(_spec.Palette.Edge, opacity));
        PolygonMeshCache.Draw(this, outline, position, rotation, size * 0.95f, new Color(_spec.Palette.Main, opacity));
        PolygonMeshCache.Draw(this, outline, position, rotation, size * 0.45f, new Color(_spec.Palette.Core, opacity));
    }

    private void DrawFlames(float opacity)
    {
        for (var flameIndex = 0; flameIndex < FlameCount; flameIndex++)
        {
            var life = Mathf.PosMod(_elapsedSeconds * 1.2f + flameIndex * 0.37f, 1f);
            var size = Mathf.Sin(life * Mathf.Pi) * (0.75f + 0.5f * Mathf.PosMod(flameIndex * 0.618f, 1f));
            var basePosition = FindFlamePosition(flameIndex) + Vector2.Up * life * 10f;
            DrawFlame(basePosition, size, new Color(_spec.Palette.Edge, 0.9f * opacity));
            DrawFlame(basePosition, size * 0.65f, new Color(_spec.Palette.Main, 0.95f * opacity));
            DrawFlame(basePosition, size * 0.35f, new Color(_spec.Palette.Core, opacity));
        }
    }

    private Vector2 FindFlamePosition(int flameIndex)
    {
        if (_spec.Kind == SkillKind.Aura)
        {
            var orbitAngle = Mathf.Tau * flameIndex / FlameCount + _elapsedSeconds * AuraTurnSpeed;
            return Vector2.FromAngle(orbitAngle) * _spec.Radius * 0.85f;
        }

        var distance = _spec.Radius * Mathf.Sqrt((flameIndex + 0.5f) / FlameCount) * 0.92f;
        return Vector2.FromAngle(flameIndex * GoldenAngle) * distance;
    }

    private void DrawFlame(Vector2 basePosition, float size, Color color)
    {
        if (size < MinimumFlameSize)
        {
            return;
        }

        PolygonMeshCache.Draw(this, FlameOutline, basePosition, 0f, size, color);
    }
}
