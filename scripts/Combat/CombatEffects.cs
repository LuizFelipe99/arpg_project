using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat;


public partial class CombatEffects : Node2D
{
    private const int MaximumParticles = 700;
    private const int ReducedMaximumParticles = 350;
    private const float FillOpacity = 0.5f;
    private const float ReducedFillOpacity = 0.3f;
    private const float ParticleDrag = 4f;
    private const float TextRiseSpeed = 46f;
    private const int MaximumFloatingTexts = 80;
    private const int TextOutlineSize = 6;
    private const float ExplosionSeconds = 0.32f;
    private const float ConeSeconds = 0.35f;
    private const int ConeSegments = 14;
    private const float SlashThickness = 0.42f;
    private const int SlashSegments = 22;
    private const float BoltSeconds = 0.16f;
    private const float BoltSegmentLength = 26f;
    private const float BoltJitter = 11f;
    private const int MaximumImpacts = 30;
    private const float ImpactOpacity = 0.95f;
    private const float ReducedImpactOpacity = 0.5f;

    private readonly List<Particle> _particles = [];
    private readonly List<FloatingText> _floatingTexts = [];
    private readonly List<Explosion> _explosions = [];
    private readonly List<Cone> _cones = [];
    private readonly List<Bolt> _bolts = [];
    private readonly RandomNumberGenerator _random = new();
    private readonly FlashLimiter _flashLimiter = new();

    private int ActiveFlashCount => _explosions.Count + _cones.Count;

    public void EmitBurst(Vector2 position, Color color, int particleCount, float speed)
    {
        var requestedCount = GameSettings.ReducesFlashes ? (particleCount + 1) / 2 : particleCount;
        var particleLimit = GameSettings.ReducesFlashes ? ReducedMaximumParticles : MaximumParticles;
        var allowedCount = Math.Min(requestedCount, particleLimit - _particles.Count);
        for (var particleIndex = 0; particleIndex < allowedCount; particleIndex++)
        {
            var direction = Vector2.FromAngle(_random.RandfRange(0f, Mathf.Tau));
            var lifetime = _random.RandfRange(0.2f, 0.55f);
            _particles.Add(new Particle(
                position,
                direction * speed * _random.RandfRange(0.3f, 1f),
                color,
                _random.RandfRange(3f, 7f),
                lifetime,
                lifetime));
        }
    }

    public void ShowText(Vector2 position, string text, Color color, int fontSize)
    {
        const float lifetime = 0.7f;
        var jitter = new Vector2(_random.RandfRange(-14f, 14f), _random.RandfRange(-6f, 6f));
        if (_floatingTexts.Count >= MaximumFloatingTexts)
        {
            _floatingTexts.RemoveAt(0);
        }

        var width = ThemeDB.FallbackFont.GetStringSize(text, fontSize: fontSize).X;
        _floatingTexts.Add(new FloatingText(position + jitter, text, color, fontSize, width, lifetime, lifetime));
    }

    public void PlayImpact(Vector2 position, float radius, string style)
    {
        if (GetChildren().OfType<ImpactSprite>().Count() >= MaximumImpacts)
        {
            return;
        }

        var impact = new ImpactSprite();
        impact.Initialize(style, position, radius, GameSettings.ReducesFlashes ? ReducedImpactOpacity : ImpactOpacity);
        AddChild(impact);
    }

    public bool ShowExplosion(Vector2 position, float radius, ElementPalette palette, bool isWarning = false)
    {
        if (!isWarning && GameSettings.ReducesFlashes)
        {
            return false;
        }

        var intensity = isWarning ? 1f : _flashLimiter.Admit(position, radius, ActiveFlashCount);
        if (intensity <= 0f)
        {
            return false;
        }

        _explosions.Add(new Explosion(position, radius, palette, ExplosionSeconds, intensity));
        return true;
    }

    public void ShowCone(ConeShape shape, ElementPalette palette)
    {
        if (GameSettings.ReducesFlashes)
        {
            return;
        }

        var intensity = _flashLimiter.Admit(shape.Origin, shape.Range, ActiveFlashCount);
        if (intensity <= 0f)
        {
            return;
        }

        _cones.Add(new Cone(shape, palette, ConeSeconds, Intensity: intensity));
        var particleCount = Mathf.CeilToInt(10 * intensity);
        for (var burstIndex = 1; burstIndex <= 3; burstIndex++)
        {
            var burstPosition = shape.Origin + shape.Direction * shape.Range * burstIndex / 3.5f;
            EmitBurst(burstPosition, palette.Main, particleCount, 300f);
        }
    }

    public void ShowSlash(ConeShape shape, ElementPalette palette)
    {
        var intensity = _flashLimiter.Admit(shape.Origin, shape.Range, ActiveFlashCount);
        if (intensity <= 0f)
        {
            return;
        }

        _cones.Add(new Cone(shape, palette, ConeSeconds, true, intensity));
    }

    public void ShowBolt(Vector2 origin, Vector2 destination, ElementPalette palette)
    {
        var segmentCount = Math.Max(2, Mathf.CeilToInt(origin.DistanceTo(destination) / BoltSegmentLength));
        var points = new Vector2[segmentCount + 1];
        points[0] = origin;
        points[segmentCount] = destination;
        for (var pointIndex = 1; pointIndex < segmentCount; pointIndex++)
        {
            var jitter = new Vector2(
                _random.RandfRange(-BoltJitter, BoltJitter),
                _random.RandfRange(-BoltJitter, BoltJitter));
            points[pointIndex] = origin.Lerp(destination, (float)pointIndex / segmentCount) + jitter;
        }

        _bolts.Add(new Bolt(points, palette, BoltSeconds));
    }

    public void Clear()
    {
        _cones.Clear();
        _bolts.Clear();
        _particles.Clear();
        _floatingTexts.Clear();
        _explosions.Clear();
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_particles.Count + _floatingTexts.Count + _explosions.Count + _cones.Count + _bolts.Count == 0)
        {
            return;
        }

        var elapsedSeconds = (float)delta;
        AdvanceParticles(elapsedSeconds);
        AdvanceFloatingTexts(elapsedSeconds);
        AdvanceExplosions(elapsedSeconds);
        AdvanceCones(elapsedSeconds);
        AdvanceBolts(elapsedSeconds);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawExplosions();
        DrawCones();
        DrawBolts();
        DrawParticles();
        DrawFloatingTexts();
    }

    private void DrawExplosions()
    {
        foreach (var explosion in _explosions)
        {
            var remainingRatio = explosion.RemainingSeconds / ExplosionSeconds;
            var fade = remainingRatio * explosion.Intensity;
            var currentRadius = explosion.Radius * (1f - remainingRatio * remainingRatio * 0.6f);
            if (explosion.Intensity >= 1f)
            {
                var fillOpacity = GameSettings.ReducesFlashes ? ReducedFillOpacity : FillOpacity;
                DrawCircle(explosion.Position, currentRadius, new Color(explosion.Palette.Edge, fillOpacity * fade));
            }

            DrawArc(explosion.Position, currentRadius, 0f, Mathf.Tau, 48,
                new Color(explosion.Palette.Main, fade), 6f);
            DrawArc(explosion.Position, currentRadius * 0.8f, 0f, Mathf.Tau, 48,
                new Color(explosion.Palette.Core, 0.5f * fade), 2f);
        }
    }

    private void DrawCones()
    {
        foreach (var slash in _cones)
        {
            if (slash.IsSlash)
            {
                DrawSlash(slash, slash.RemainingSeconds / ConeSeconds);
            }
        }

        foreach (var cone in _cones)
        {
            if (cone.IsSlash)
            {
                continue;
            }

            var remainingRatio = cone.RemainingSeconds / ConeSeconds;
            var fade = remainingRatio * cone.Intensity;
            var range = cone.Shape.Range * (1f - remainingRatio * remainingRatio * 0.7f);
            DrawColoredPolygon(CreateConeOutline(cone.Shape, range, 1f), new Color(cone.Palette.Edge, 0.7f * fade));
            DrawColoredPolygon(
                CreateConeOutline(cone.Shape, range * 0.75f, 0.6f),
                new Color(cone.Palette.Main, 0.75f * fade));
            DrawColoredPolygon(
                CreateConeOutline(cone.Shape, range * 0.45f, 0.35f),
                new Color(cone.Palette.Core, 0.7f * fade));
        }
    }

    private void DrawSlash(Cone slash, float remainingRatio)
    {
        var sweepRatio = Mathf.Min(1f, (1f - remainingRatio) * 2.2f);
        var palette = slash.Palette;
        var fade = remainingRatio * slash.Intensity;
        DrawCrescent(slash.Shape, sweepRatio, 1f, new Color(palette.Edge, 0.6f * fade));
        DrawCrescent(slash.Shape, sweepRatio, 0.65f, new Color(palette.Main, 0.85f * fade));
        DrawCrescent(slash.Shape, sweepRatio, 0.25f, new Color(palette.Core, fade));
    }

    private void DrawCrescent(ConeShape shape, float sweepRatio, float thicknessRatio, Color color)
    {
        var (previousOuter, previousInner) = FindCrescentEdge(shape, 0f, sweepRatio, thicknessRatio);
        for (var segmentIndex = 1; segmentIndex <= SlashSegments; segmentIndex++)
        {
            var progress = (float)segmentIndex / SlashSegments;
            var (outer, inner) = FindCrescentEdge(shape, progress, sweepRatio, thicknessRatio);
            DrawPrimitive([previousOuter, outer, inner, previousInner], [color, color, color, color], []);
            (previousOuter, previousInner) = (outer, inner);
        }
    }

    private static (Vector2 Outer, Vector2 Inner) FindCrescentEdge(
        ConeShape shape,
        float progress,
        float sweepRatio,
        float thicknessRatio)
    {
        var direction = shape.Direction.Rotated(shape.HalfAngle * (2f * progress * sweepRatio - 1f));
        var thickness = shape.Range * SlashThickness * thicknessRatio * Mathf.Sin(progress * Mathf.Pi);
        return (shape.Origin + direction * shape.Range, shape.Origin + direction * (shape.Range - thickness));
    }

    private static Vector2[] CreateConeOutline(ConeShape shape, float range, float widthRatio)
    {
        var outline = new Vector2[ConeSegments + 2];
        outline[0] = shape.Origin;
        for (var segmentIndex = 0; segmentIndex <= ConeSegments; segmentIndex++)
        {
            var angle = shape.HalfAngle * widthRatio * (2f * segmentIndex / ConeSegments - 1f);
            var flicker = segmentIndex % 2 == 0 ? 1f : 0.88f;
            outline[segmentIndex + 1] = shape.Origin + shape.Direction.Rotated(angle) * range * flicker;
        }

        return outline;
    }

    private void DrawBolts()
    {
        foreach (var bolt in _bolts)
        {
            var opacity = bolt.RemainingSeconds / BoltSeconds;
            DrawPolyline(bolt.Points, new Color(bolt.Palette.Main, opacity * 0.5f), 9f);
            DrawPolyline(bolt.Points, new Color(bolt.Palette.Core, opacity), 3f);
        }
    }

    private void DrawParticles()
    {
        foreach (var particle in _particles)
        {
            var remainingRatio = particle.RemainingSeconds / particle.LifetimeSeconds;
            var size = Vector2.One * particle.Size * remainingRatio;
            DrawRect(new Rect2(particle.Position - size / 2f, size), particle.Color);
        }
    }

    private void DrawFloatingTexts()
    {
        var font = ThemeDB.FallbackFont;
        foreach (var text in _floatingTexts)
        {
            var opacity = Mathf.Min(1f, text.RemainingSeconds / text.LifetimeSeconds * 2f);
            var textPosition = text.Position + Vector2.Left * text.Width / 2f;
            DrawStringOutline(font, textPosition, text.Content, fontSize: text.FontSize, size: TextOutlineSize,
                modulate: new Color(0f, 0f, 0f, opacity));
            DrawString(font, textPosition, text.Content, fontSize: text.FontSize,
                modulate: new Color(text.Color, opacity));
        }
    }

    private void AdvanceParticles(float elapsedSeconds)
    {
        var velocityRetention = Mathf.Exp(-ParticleDrag * elapsedSeconds);
        for (var particleIndex = _particles.Count - 1; particleIndex >= 0; particleIndex--)
        {
            var particle = _particles[particleIndex];
            _particles[particleIndex] = particle with
            {
                Position = particle.Position + particle.Velocity * elapsedSeconds,
                Velocity = particle.Velocity * velocityRetention,
                RemainingSeconds = particle.RemainingSeconds - elapsedSeconds
            };
        }

        _particles.RemoveAll(particle => particle.RemainingSeconds <= 0f);
    }

    private void AdvanceFloatingTexts(float elapsedSeconds)
    {
        for (var textIndex = _floatingTexts.Count - 1; textIndex >= 0; textIndex--)
        {
            var text = _floatingTexts[textIndex];
            _floatingTexts[textIndex] = text with
            {
                Position = text.Position + Vector2.Up * TextRiseSpeed * elapsedSeconds,
                RemainingSeconds = text.RemainingSeconds - elapsedSeconds
            };
        }

        _floatingTexts.RemoveAll(text => text.RemainingSeconds <= 0f);
    }

    private void AdvanceExplosions(float elapsedSeconds)
    {
        for (var explosionIndex = 0; explosionIndex < _explosions.Count; explosionIndex++)
        {
            var explosion = _explosions[explosionIndex];
            _explosions[explosionIndex] = explosion with
            {
                RemainingSeconds = explosion.RemainingSeconds - elapsedSeconds
            };
        }

        _explosions.RemoveAll(explosion => explosion.RemainingSeconds <= 0f);
    }

    private void AdvanceCones(float elapsedSeconds)
    {
        for (var coneIndex = 0; coneIndex < _cones.Count; coneIndex++)
        {
            var cone = _cones[coneIndex];
            _cones[coneIndex] = cone with { RemainingSeconds = cone.RemainingSeconds - elapsedSeconds };
        }

        _cones.RemoveAll(cone => cone.RemainingSeconds <= 0f);
    }

    private void AdvanceBolts(float elapsedSeconds)
    {
        for (var boltIndex = 0; boltIndex < _bolts.Count; boltIndex++)
        {
            var bolt = _bolts[boltIndex];
            _bolts[boltIndex] = bolt with { RemainingSeconds = bolt.RemainingSeconds - elapsedSeconds };
        }

        _bolts.RemoveAll(bolt => bolt.RemainingSeconds <= 0f);
    }

    private readonly record struct Cone(
        ConeShape Shape,
        ElementPalette Palette,
        float RemainingSeconds,
        bool IsSlash = false,
        float Intensity = 1f);

    private readonly record struct Bolt(
        Vector2[] Points,
        ElementPalette Palette,
        float RemainingSeconds);

    private readonly record struct Explosion(
        Vector2 Position,
        float Radius,
        ElementPalette Palette,
        float RemainingSeconds,
        float Intensity);

    private readonly record struct Particle(
        Vector2 Position,
        Vector2 Velocity,
        Color Color,
        float Size,
        float RemainingSeconds,
        float LifetimeSeconds);

    private readonly record struct FloatingText(
        Vector2 Position,
        string Content,
        Color Color,
        int FontSize,
        float Width,
        float RemainingSeconds,
        float LifetimeSeconds);
}
