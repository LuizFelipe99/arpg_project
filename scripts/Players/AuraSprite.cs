using Godot;

namespace ArpgBase.Players;

public partial class AuraSprite : Node2D
{
    private const float FloorSquash = 0.45f;
    private const float BodyHeight = 66f;
    private const float CrownHeight = 88f;
    private const float AuraRadius = 30f;
    private const float FloorRingRadius = 36f;
    private const float OutlineWidth = 1.3f;
    private const float OutlineDarkening = 0.7f;
    private const float OutlineOpacity = 0.7f;
    private const float HaloOpacity = 0.48f;
    private const float FloorGlowOpacity = 0.75f;
    private const int GlowTextureSize = 128;
    private const int MoteCount = 14;
    private const float MotePhaseStep = 5f / MoteCount;
    private const int RippleCount = 3;
    private const int CrownPointCount = 7;
    private const int WispCount = 4;
    private const int ShardCount = 5;
    private const int HourCount = 12;
    private const int CurveSegments = 48;

    private static readonly Rect2 HaloArea = new(-62f, -108f, 124f, 140f);
    private static readonly Rect2 FloorGlowArea = new(-58f, -58f, 116f, 116f);
    private static readonly GradientTexture2D SoftGlow = CreateSoftGlow();

    private readonly bool _isInFront;

    private AuraDefinition? _aura;
    private Color _mainColor;
    private Color _lightColor;
    private Color _outlineColor;
    private float _elapsedSeconds;

    private AuraSprite(bool isInFront)
    {
        _isInFront = isInFront;
        ShowBehindParent = !isInFront;
        Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
    }

    public static AuraSprite[] Attach(Node2D owner, AuraDefinition aura)
    {
        AuraSprite[] layers = [new AuraSprite(false), new AuraSprite(true)];
        foreach (var layer in layers)
        {
            owner.AddChild(layer);
            layer.Wear(aura);
        }

        return layers;
    }

    public void Wear(AuraDefinition aura)
    {
        if (aura == _aura)
        {
            return;
        }

        _aura = aura;
        Visible = aura.Style != AuraStyle.None;
        SetProcess(Visible);
        if (Visible)
        {
            _mainColor = Color.FromHtml(aura.ColorHexes[0]);
            _lightColor = Color.FromHtml(aura.ColorHexes[^1]);
            _outlineColor = _mainColor.Darkened(OutlineDarkening);
        }

        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _elapsedSeconds += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawHalo();
        switch (_aura?.Style)
        {
            case AuraStyle.RisingMotes:
                DrawFloorBase();
                DrawMotes(isRising: true);
                break;
            case AuraStyle.FallingMotes:
                DrawFloorBase();
                DrawMotes(isRising: false);
                break;
            case AuraStyle.Ripples:
                DrawRipples();
                break;
            case AuraStyle.Crown:
                DrawFloorBase();
                DrawCrown();
                break;
            case AuraStyle.Wisps:
                DrawFloorBase();
                DrawWisps();
                break;
            case AuraStyle.Sigil:
                DrawSigil();
                break;
            case AuraStyle.Shards:
                DrawFloorBase();
                DrawShards();
                break;
            case AuraStyle.Clock:
                DrawClock();
                break;
        }
    }

    private static GradientTexture2D CreateSoftGlow()
    {
        return new GradientTexture2D
        {
            Gradient = new Gradient
            {
                Offsets = [0f, 0.45f, 1f],
                Colors = [Colors.White, new Color(Colors.White, 0.6f), new Color(Colors.White, 0f)]
            },
            Width = GlowTextureSize,
            Height = GlowTextureSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f)
        };
    }

    private void DrawHalo()
    {
        if (_isInFront || _aura is null || _aura.Style == AuraStyle.None)
        {
            return;
        }

        var breath = 1f + Mathf.Sin(_elapsedSeconds * 0.9f) * 0.1f;
        DrawTextureRect(SoftGlow, HaloArea, false, new Color(_mainColor, HaloOpacity * breath));
    }

    private void DrawFloorGlow()
    {
        if (_isInFront)
        {
            return;
        }

        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, FloorSquash));
        DrawTextureRect(SoftGlow, FloorGlowArea, false, new Color(_mainColor, FloorGlowOpacity));
        DrawSetTransform(Vector2.Zero);
    }

    private void DrawFloorBase()
    {
        if (_isInFront)
        {
            return;
        }

        DrawFloorGlow();
        DrawFloorRing(FloorRingRadius, new Color(_lightColor, 0.75f), 1.8f);
    }

    private void DrawMotes(bool isRising)
    {
        for (var index = 0; index < MoteCount; index++)
        {
            var progress = Mathf.PosMod(_elapsedSeconds * (isRising ? 0.28f : 0.2f) + index * MotePhaseStep, 1f);
            var angle = index * 2.4f + _elapsedSeconds * 0.35f;
            if (!BelongsToLayer(angle))
            {
                continue;
            }

            var height = (isRising ? progress : 1f - progress) * (BodyHeight + 14f);
            var sway = Mathf.Sin(_elapsedSeconds * 1.1f + index) * 3f;
            var position = PlaceAround(angle, AuraRadius - 4f) + new Vector2(sway, -height);
            var color = new Color(index % 3 == 0 ? _lightColor : _mainColor, Mathf.Sin(progress * Mathf.Pi) );
            var size = 3f + index % 3 * 0.9f;
            if (isRising)
            {
                DrawDiamond(position, size, size * 1.8f, color);
            }
            else
            {
                DrawFlake(position, size + 2f, color);
            }
        }
    }

    private void DrawRipples()
    {
        if (_isInFront)
        {
            return;
        }

        DrawFloorGlow();
        for (var index = 0; index < RippleCount; index++)
        {
            var progress = Mathf.PosMod(_elapsedSeconds * 0.22f + (float)index / RippleCount, 1f);
            var color = new Color(_mainColor.Lerp(_lightColor, progress), (1f - progress) * Mathf.Min(1f, progress * 5f));
            DrawFloorRing(14f + progress * 36f, color, 3f);
        }
    }

    private void DrawCrown()
    {
        for (var index = 0; index < CrownPointCount; index++)
        {
            var angle = Mathf.Tau * index / CrownPointCount + _elapsedSeconds * 0.3f;
            if (!BelongsToLayer(angle))
            {
                continue;
            }

            var bob = Mathf.Sin(_elapsedSeconds * 1.2f + index * 0.9f) * 1.5f;
            var position = PlaceAround(angle, 20f) + new Vector2(0f, -CrownHeight + bob);
            DrawDiamond(position, 4f, 8.5f, _mainColor);
            DrawColoredPolygon(CreateDiamond(position, 1.8f, 4.5f), _lightColor);
        }
    }

    private void DrawWisps()
    {
        for (var index = 0; index < WispCount; index++)
        {
            for (var tail = 5; tail >= 0; tail--)
            {
                var angle = Mathf.Tau * index / WispCount + _elapsedSeconds * 0.7f - tail * 0.13f;
                if (!BelongsToLayer(angle))
                {
                    continue;
                }

                var height = 22f + Mathf.Sin(_elapsedSeconds * 0.8f + index * 2f - tail * 0.13f) * 12f;
                var position = PlaceAround(angle, AuraRadius + 3f) + new Vector2(0f, -height);
                var strength = 1f - tail / 6f;
                DrawCircle(position, 6.5f * strength + 1f, new Color(_mainColor, 0.5f * strength));
                if (tail == 0)
                {
                    DrawCircle(position, 3.4f + OutlineWidth, new Color(_outlineColor, OutlineOpacity));
                    DrawCircle(position, 3.4f, _lightColor);
                }
            }
        }
    }

    private void DrawSigil()
    {
        if (_isInFront)
        {
            return;
        }

        DrawFloorGlow();
        var alpha = 0.85f + Mathf.Sin(_elapsedSeconds * 0.9f) * 0.1f;
        DrawFloorRing(44f, new Color(_lightColor, alpha), 2.4f);
        DrawFloorRing(37f, new Color(_mainColor, alpha), 1.4f);
        var turn = _elapsedSeconds * 0.15f;
        DrawFloorSquare(turn, 37f, new Color(_lightColor, alpha));
        DrawFloorSquare(turn + Mathf.Pi / 4f, 37f, new Color(_mainColor, alpha));
    }

    private void DrawShards()
    {
        for (var index = 0; index < ShardCount; index++)
        {
            var angle = Mathf.Tau * index / ShardCount + _elapsedSeconds * 0.45f;
            if (!BelongsToLayer(angle))
            {
                continue;
            }

            var height = 24f + index % 2 * 10f + Mathf.Sin(_elapsedSeconds + index) * 3f;
            var position = PlaceAround(angle, AuraRadius + 7f) + new Vector2(0f, -height);
            DrawDiamond(position, 5f, 11f, _mainColor);
            DrawColoredPolygon(
                [position + new Vector2(0f, -11f), position + new Vector2(-5f, 0f), position + new Vector2(0f, 11f)],
                _lightColor);
        }
    }

    private void DrawClock()
    {
        if (_isInFront)
        {
            return;
        }

        DrawFloorGlow();
        DrawFloorRing(45f, new Color(_mainColor, 0.95f), 2.6f);
        for (var hour = 0; hour < HourCount; hour++)
        {
            var angle = Mathf.Tau * hour / HourCount;
            var length = hour % 3 == 0 ? 8f : 4f;
            DrawOutlinedLine(PlaceAround(angle, 42f), PlaceAround(angle, 42f - length), _lightColor, 2.2f);
        }

        DrawOutlinedLine(Vector2.Zero, PlaceAround(_elapsedSeconds * 0.4f, 34f), _lightColor, 2f);
        DrawOutlinedLine(Vector2.Zero, PlaceAround(_elapsedSeconds * 0.05f, 24f), _mainColor, 3f);
    }

    private bool BelongsToLayer(float angle) => Mathf.Sin(angle) >= 0f == _isInFront;

    private static Vector2 PlaceAround(float angle, float radius)
    {
        return new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * FloorSquash);
    }

    private void DrawFloorRing(float radius, Color color, float width)
    {
        var points = new Vector2[CurveSegments + 1];
        for (var index = 0; index <= CurveSegments; index++)
        {
            points[index] = PlaceAround(Mathf.Tau * index / CurveSegments, radius);
        }

        DrawOutlinedPath(points, color, width);
    }

    private void DrawFloorSquare(float turn, float radius, Color color)
    {
        var points = Enumerable.Range(0, 5).Select(corner => PlaceAround(turn + Mathf.Pi / 2f * corner, radius)).ToArray();
        DrawOutlinedPath(points, color, 1.8f);
    }

    private void DrawOutlinedPath(Vector2[] points, Color color, float width)
    {
        DrawPolyline(points, OutlineFor(color), width + OutlineWidth * 2f, true);
        DrawPolyline(points, color, width, true);
    }

    private void DrawOutlinedLine(Vector2 start, Vector2 end, Color color, float width)
    {
        DrawLine(start, end, OutlineFor(color), width + OutlineWidth * 2f, true);
        DrawLine(start, end, color, width, true);
    }

    private void DrawDiamond(Vector2 center, float halfWidth, float halfHeight, Color color)
    {
        DrawColoredPolygon(
            CreateDiamond(center, halfWidth + OutlineWidth, halfHeight + OutlineWidth * 1.6f), OutlineFor(color));
        DrawColoredPolygon(CreateDiamond(center, halfWidth, halfHeight), color);
    }

    private void DrawFlake(Vector2 center, float radius, Color color)
    {
        for (var arm = 0; arm < 3; arm++)
        {
            var reach = Vector2.FromAngle(Mathf.Pi / 3f * arm + Mathf.Pi / 6f) * radius;
            DrawOutlinedLine(center - reach, center + reach, color, 1.4f);
        }
    }

    private Color OutlineFor(Color color) => new(_outlineColor, color.A * OutlineOpacity);

    private static Vector2[] CreateDiamond(Vector2 center, float halfWidth, float halfHeight)
    {
        return
        [
            center + new Vector2(0f, -halfHeight),
            center + new Vector2(halfWidth, 0f),
            center + new Vector2(0f, halfHeight),
            center + new Vector2(-halfWidth, 0f)
        ];
    }
}
