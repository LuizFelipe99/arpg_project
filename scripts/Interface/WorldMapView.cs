using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public enum MapZoneState
{
    Hidden,
    Available,
    BossLair,
    Current
}

public partial class WorldMapView : Control
{
    private const float MarkerRadius = 15f;
    private const float MapScale = 2f / ArtResolution.SpriteDensity;
    private const float WheelScrollDistance = 90f;
    private const float RouteDotSpacing = 13f;
    private const float RouteCurvature = 0.14f;
    private const int RouteSampleCount = 40;
    private const int LabelFontSize = 15;
    private static string ObjectiveText => Localize("Missão");

    private static readonly Rect2 ClickableArea = new(-58f, -24f, 116f, 70f);
    private static readonly Color OutlineColor = InterfacePalette.Night;
    private static readonly Color RevealedRouteColor = new(1f, 0.86f, 0.5f);
    private static readonly Color HiddenRouteColor = new(0.6f, 0.58f, 0.66f, 0.5f);
    private static readonly Color HiddenLabelColor = InterfacePalette.Muted;

    private static readonly Dictionary<MapZoneState, Color> MarkerColors = new()
    {
        [MapZoneState.Hidden] = new Color(0.3f, 0.29f, 0.36f),
        [MapZoneState.Available] = new Color(0.22f, 0.6f, 0.85f),
        [MapZoneState.BossLair] = new Color(0.72f, 0.16f, 0.16f),
        [MapZoneState.Current] = new Color(0.95f, 0.7f, 0.22f)
    };

    [Export] private Texture2D _mapTexture = null!;
    [Export] private Texture2D _fogTexture = null!;
    [Export] private Texture2D _townTexture = null!;
    [Export] private Texture2D _bossTexture = null!;

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private float _elapsedSeconds;
    private float _scrollPosition;

    public event Action<ZoneDefinition>? ZoneClicked;

    private Vector2 MapSize => _mapTexture.GetSize() * MapScale;

    public ObjectiveMarker? Objective { get; set; }
    public ZoneDefinition? CurrentZone { get; set; }
    public ZoneDefinition? HoveredZone { get; private set; }

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
    }

    public void FocusOn(IReadOnlyCollection<ZoneDefinition> zones)
    {
        var averagePosition = zones.Average(zone => zone.MapPosition.X) * MapSize.X;
        ScrollTo(averagePosition - Size.X / 2f);
    }

    public MapZoneState GetState(ZoneDefinition zone)
    {
        if (zone.Id == CurrentZone?.Id)
        {
            return MapZoneState.Current;
        }

        if (zone.Kind == ZoneKind.Boss)
        {
            return IsLairKnown(zone) ? MapZoneState.BossLair : MapZoneState.Hidden;
        }

        return _character.World.HasUnlocked(zone) ? MapZoneState.Available : MapZoneState.Hidden;
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        _elapsedSeconds += (float)delta;
        HoveredZone = FindZoneAt(GetLocalMousePosition());
        MouseDefaultCursorShape = HoveredZone is not null && GetState(HoveredZone) == MapZoneState.Available
            ? CursorShape.PointingHand
            : CursorShape.Arrow;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseMotion mouseMotion)
        {
            Drag(mouseMotion);
            return;
        }

        if (inputEvent is not InputEventMouseButton { Pressed: true } mouseButton)
        {
            return;
        }

        if (mouseButton.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            var direction = mouseButton.ButtonIndex == MouseButton.WheelUp ? -1f : 1f;
            ScrollTo(_scrollPosition + direction * WheelScrollDistance);
            return;
        }

        var clickedZone = mouseButton.ButtonIndex == MouseButton.Left ? FindZoneAt(mouseButton.Position) : null;
        if (clickedZone is null)
        {
            return;
        }

        AcceptEvent();
        ZoneClicked?.Invoke(clickedZone);
    }

    public override void _Draw()
    {
        DrawTextureRect(_mapTexture, new Rect2(Vector2.Left * _scrollPosition, MapSize), false);
        foreach (var zone in _catalog.Zones.Where(zone => GetState(zone) == MapZoneState.Hidden))
        {
            DrawFog(zone);
        }

        foreach (var zone in _catalog.Zones.Where(zone => zone.NextZoneId is not null))
        {
            DrawRoute(zone, _catalog.GetZone(zone.NextZoneId!));
        }

        foreach (var zone in _catalog.Zones)
        {
            DrawMarker(zone);
        }
    }

    private void Drag(InputEventMouseMotion mouseMotion)
    {
        if (!mouseMotion.ButtonMask.HasFlag(MouseButtonMask.Left))
        {
            return;
        }

        ScrollTo(_scrollPosition - mouseMotion.Relative.X);
    }

    private void ScrollTo(float position)
    {
        _scrollPosition = Mathf.Clamp(position, 0f, Mathf.Max(0f, MapSize.X - Size.X));
    }

    private bool IsLairKnown(ZoneDefinition lair)
    {
        return _catalog.Zones.Any(zone => zone.NextZoneId == lair.Id && _character.World.HasUnlocked(zone));
    }

    private Vector2 GetMarkerPosition(ZoneDefinition zone)
    {
        return new Vector2(zone.MapPosition.X, zone.MapPosition.Y) * MapSize + Vector2.Left * _scrollPosition;
    }

    private ZoneDefinition? FindZoneAt(Vector2 position)
    {
        return _catalog.Zones.FirstOrDefault(zone => ClickableArea.HasPoint(position - GetMarkerPosition(zone)));
    }

    private void DrawFog(ZoneDefinition zone)
    {
        var drift = new Vector2(Mathf.Sin(_elapsedSeconds * 0.4f + zone.MapPosition.X * 20f) * 5f, 0f);
        var fogSize = _fogTexture.GetSize() * MapScale;
        DrawTextureRect(_fogTexture, new Rect2(GetMarkerPosition(zone) - fogSize / 2f + drift, fogSize), false);
    }

    private void DrawRoute(ZoneDefinition origin, ZoneDefinition destination)
    {
        var start = GetMarkerPosition(origin);
        var end = GetMarkerPosition(destination);
        var control = (start + end) / 2f + (end - start).Orthogonal() * RouteCurvature;
        var isRevealed = GetState(origin) != MapZoneState.Hidden && GetState(destination) != MapZoneState.Hidden;
        var color = isRevealed ? RevealedRouteColor : HiddenRouteColor;
        var lastDot = start;
        for (var sampleIndex = 1; sampleIndex < RouteSampleCount; sampleIndex++)
        {
            var progress = (float)sampleIndex / RouteSampleCount;
            var point = start.Lerp(control, progress).Lerp(control.Lerp(end, progress), progress);
            var isUnderMarker = Mathf.Min(point.DistanceTo(start), point.DistanceTo(end)) < MarkerRadius + 8f;
            if (isUnderMarker || point.DistanceTo(lastDot) < RouteDotSpacing)
            {
                continue;
            }

            lastDot = point;
            DrawCircle(point, 5f, new Color(OutlineColor, color.A));
            DrawCircle(point, 3f, color);
        }
    }

    private void DrawMarker(ZoneDefinition zone)
    {
        var state = GetState(zone);
        var position = GetMarkerPosition(zone);
        var color = MarkerColors[state];
        var radius = zone == HoveredZone ? MarkerRadius + 3f : MarkerRadius;
        if (state == MapZoneState.Current)
        {
            var pulse = 0.5f + 0.5f * Mathf.Sin(_elapsedSeconds * 3f);
            DrawArc(position, radius + 7f + pulse * 4f, 0f, Mathf.Tau, 40, new Color(color, 0.9f - pulse * 0.5f), 3f);
        }

        if (zone.Id == Objective?.DestinationZoneId)
        {
            DrawArc(position, radius + 10f, 0f, Mathf.Tau, 40, ObjectiveMarker.MarkerColor, 4f, true);
            DrawCenteredText(ObjectiveText, position + Vector2.Up * (radius + 18f), LabelFontSize, ObjectiveMarker.MarkerColor);
        }

        DrawCircle(position, radius + 4f, OutlineColor);
        DrawCircle(position, radius + 2f, color.Lightened(0.35f));
        DrawCircle(position, radius - 1f, color.Darkened(0.35f));
        DrawMarkerSymbol(zone, state, position, color);
        DrawMechanicBadges(zone, state, position);
        DrawLabel(zone, state, position + Vector2.Down * (MarkerRadius + 22f));
    }

    private void DrawMarkerSymbol(ZoneDefinition zone, MapZoneState state, Vector2 position, Color color)
    {
        if (state == MapZoneState.Hidden)
        {
            DrawCenteredText("?", position + Vector2.Down * 6f, 17, HiddenLabelColor);
            return;
        }

        if (zone.Kind == ZoneKind.Hunt)
        {
            DrawCircle(position, MarkerRadius * 0.45f, color.Lightened(0.6f));
            return;
        }

        var texture = zone.IsTown ? _townTexture : _bossTexture;
        var symbolSize = Vector2.One * MarkerRadius * 1.5f;
        DrawTextureRect(texture, new Rect2(position - symbolSize / 2f, symbolSize), false);
    }

    private void DrawMechanicBadges(ZoneDefinition zone, MapZoneState state, Vector2 position)
    {
        if (state == MapZoneState.Hidden)
        {
            return;
        }

        var badgeCenter = position + new Vector2(MarkerRadius, -MarkerRadius);
        foreach (var mechanic in _character.World.FindActiveMechanics(zone, _character.World.Difficulty))
        {
            DrawBadge(badgeCenter, 8f, OutlineColor);
            DrawBadge(badgeCenter, 6f, Color.FromHtml(mechanic.ColorHex));
            badgeCenter += Vector2.Left * 14f;
        }
    }

    private void DrawBadge(Vector2 center, float radius, Color color)
    {
        DrawColoredPolygon(
            [
                center + Vector2.Up * radius, center + Vector2.Right * radius,
                center + Vector2.Down * radius, center + Vector2.Left * radius
            ],
            color);
    }

    private void DrawLabel(ZoneDefinition zone, MapZoneState state, Vector2 position)
    {
        if (state == MapZoneState.Hidden)
        {
            DrawCenteredText(Localize("Desconhecido"), position, LabelFontSize - 2, HiddenLabelColor);
            return;
        }

        var labelColor = state == MapZoneState.Current ? MarkerColors[state].Lightened(0.35f) : Colors.White;
        DrawCenteredText(zone.Name, position, LabelFontSize, labelColor);
    }

    private void DrawCenteredText(string text, Vector2 position, int fontSize, Color color)
    {
        var font = ThemeDB.FallbackFont;
        var textWidth = font.GetStringSize(text, fontSize: fontSize).X;
        var origin = position + Vector2.Left * textWidth / 2f;
        DrawStringOutline(font, origin, text, fontSize: fontSize, size: 7, modulate: OutlineColor);
        DrawString(font, origin, text, fontSize: fontSize, modulate: color);
    }
}
