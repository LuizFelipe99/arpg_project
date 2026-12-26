using Godot;

namespace ArpgBase.Players;

public partial class AuraSprite : Node2D
{
    private const float FloorSquash = 0.45f;
    private const float BodyHeight = 66f;
    private const float CrownHeight = 88f;
    private const float AuraRadius = 26f;
    private const int MoteCount = 9;
    private const int RippleCount = 3;
    private const int CrownPointCount = 7;
    private const int WispCount = 3;
    private const int ShardCount = 4;
    private const int HourCount = 12;
    private const int CurveSegments = 48;

    private readonly bool _isInFront;

    private AuraDefinition? _aura;
    private Color _mainColor;
    private Color _lightColor;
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
        switch (_aura?.Style)
        {
            case AuraStyle.RisingMotes:
                DrawFloorGlow();
                DrawMotes(isRising: true);
                break;
            case AuraStyle.FallingMotes:
                DrawFloorGlow();
                DrawMotes(isRising: false);
                break;
            case AuraStyle.Ripples:
                DrawRipples();
                break;
            case AuraStyle.Crown:
                DrawFloorGlow();
                DrawCrown();
                break;
            case AuraStyle.Wisps:
                DrawFloorGlow();
                DrawWisps();
                break;
            case AuraStyle.Sigil:
                DrawSigil();
                break;
            case AuraStyle.Shards:
                DrawFloorGlow();
                DrawShards();
                break;
            case AuraStyle.Clock:
                DrawClock();
                break;
        }
    }

    private void DrawFloorGlow()
    {
        if (_isInFront)
        {
            return;
        }

        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, FloorSquash));
        for (var ring = 0; ring < 4; ring++)
        {
            DrawCircle(Vector2.Zero, AuraRadius + 8f - ring * 7f, new Color(_mainColor, 0.12f));
        }

        DrawSetTransform(Vector2.Zero);
    }

    private void DrawMotes(bool isRising)
    {
        for (var index = 0; index < MoteCount; index++)
        {
            var progress = Mathf.PosMod(_elapsedSeconds * (isRising ? 0.28f : 0.2f) + index * 0.382f, 1f);
            var angle = index * 2.4f + _elapsedSeconds * 0.35f;
            if (!BelongsToLayer(angle))
            {
                continue;
            }

            var height = (isRising ? progress : 1f - progress) * (BodyHeight + 14f);
            var sway = Mathf.Sin(_elapsedSeconds * 1.1f + index) * 3f;
            var position = PlaceAround(angle, AuraRadius - 4f) + new Vector2(sway, -height);
            var color = new Color(index % 3 == 0 ? _lightColor : _mainColor, Mathf.Sin(progress * Mathf.Pi) * 0.9f);
            var size = 2f + index % 3 * 0.7f;
            if (isRising)
            {
                DrawDiamond(position, size, size * 1.8f, color);
            }
            else
            {
                DrawFlake(position, size + 1.2f, color);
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
            var color = new Color(_mainColor.Lerp(_lightColor, progress), (1f - progress) * Mathf.Min(1f, progress * 5f) * 0.6f);
            DrawFloorRing(12f + progress * 28f, color, 2f);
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
            var position = PlaceAround(angle, 17f) + new Vector2(0f, -CrownHeight + bob);
            DrawDiamond(position, 2.6f, 6f, new Color(_mainColor, 0.85f));
            DrawDiamond(position, 1.1f, 3f, new Color(_lightColor, 0.9f));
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
                DrawCircle(position, 4.5f * strength + 0.8f, new Color(_mainColor, 0.3f * strength));
                if (tail == 0)
                {
                    DrawCircle(position, 2.2f, new Color(_lightColor, 0.9f));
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
        var alpha = 0.5f + Mathf.Sin(_elapsedSeconds * 0.9f) * 0.1f;
        DrawFloorRing(34f, new Color(_mainColor, alpha), 1.8f);
        DrawFloorRing(29f, new Color(_mainColor, alpha * 0.7f), 1f);
        var turn = _elapsedSeconds * 0.15f;
        DrawFloorSquare(turn, 29f, new Color(_lightColor, alpha * 0.7f));
        DrawFloorSquare(turn + Mathf.Pi / 4f, 29f, new Color(_mainColor, alpha));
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
            var position = PlaceAround(angle, AuraRadius + 5f) + new Vector2(0f, -height);
            DrawDiamond(position, 3.6f, 8f, new Color(_mainColor, 0.8f));
            DrawColoredPolygon(
                [position + new Vector2(0f, -8f), position + new Vector2(-3.6f, 0f), position + new Vector2(0f, 8f)],
                new Color(_lightColor, 0.75f));
        }
    }

    private void DrawClock()
    {
        if (_isInFront)
        {
            return;
        }

        DrawFloorGlow();
        DrawFloorRing(35f, new Color(_mainColor, 0.55f), 1.8f);
        for (var hour = 0; hour < HourCount; hour++)
        {
            var angle = Mathf.Tau * hour / HourCount;
            var length = hour % 3 == 0 ? 8f : 4f;
            DrawLine(
                PlaceAround(angle, 33f), PlaceAround(angle, 33f - length), new Color(_lightColor, 0.7f), 1.6f, true);
        }

        DrawLine(Vector2.Zero, PlaceAround(_elapsedSeconds * 0.4f, 27f), new Color(_lightColor, 0.75f), 1.6f, true);
        DrawLine(Vector2.Zero, PlaceAround(_elapsedSeconds * 0.05f, 18f), new Color(_mainColor, 0.85f), 2.4f, true);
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

        DrawPolyline(points, color, width, true);
    }

    private void DrawFloorSquare(float turn, float radius, Color color)
    {
        var points = Enumerable.Range(0, 5).Select(corner => PlaceAround(turn + Mathf.Pi / 2f * corner, radius)).ToArray();
        DrawPolyline(points, color, 1.4f, true);
    }

    private void DrawDiamond(Vector2 center, float halfWidth, float halfHeight, Color color)
    {
        DrawColoredPolygon(
            [
                center + new Vector2(0f, -halfHeight),
                center + new Vector2(halfWidth, 0f),
                center + new Vector2(0f, halfHeight),
                center + new Vector2(-halfWidth, 0f)
            ],
            color);
    }

    private void DrawFlake(Vector2 center, float radius, Color color)
    {
        for (var arm = 0; arm < 3; arm++)
        {
            var reach = Vector2.FromAngle(Mathf.Pi / 3f * arm + Mathf.Pi / 6f) * radius;
            DrawLine(center - reach, center + reach, color, 1f, true);
        }
    }
}
