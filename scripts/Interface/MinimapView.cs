using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class MinimapView : Control
{
    private const float ZoomStep = 1.25f;
    private const float MinimumZoom = 0.5f;
    private const float MaximumZoom = 3f;
    private const float BeaconEdgeMargin = 7f;

    private static readonly Color BackgroundColor = new(0.04f, 0.04f, 0.07f, 0.72f);
    private static readonly Color BorderColor = new(0.42f, 0.37f, 0.52f);
    private static readonly Color PlayerColor = new(1f, 1f, 1f);
    private static readonly Color EnemyColor = new(1f, 0.3f, 0.3f);
    private static readonly Color WaypointColor = new(0.3f, 0.85f, 1f);
    private static readonly Color ExitColor = new(0.85f, 0.45f, 1f);
    private static readonly Color TownPortalColor = new(0.35f, 0.6f, 1f);
    private static readonly Color MerchantColor = new(0.5f, 0.95f, 0.6f);
    private static readonly Color StashColor = new(1f, 0.9f, 0.5f);
    private static readonly Color WorkbenchColor = new(1f, 0.66f, 0.25f);
    private static readonly Color FountainColor = new(0.4f, 1f, 0.75f);

    [Export] private float _pixelsPerCell = 4f;
    [Export] private bool _isCenteredOnPlayer = true;
    [Export] private bool _isAreaMap;

    private Player _player = null!;
    private EnemyHorde _horde = null!;
    private Zone? _zone;
    private float _zoom = 1f;

    private float PixelsPerCell => _pixelsPerCell * _zoom;

    public void Initialize(Player player, EnemyHorde horde)
    {
        _player = player;
        _horde = horde;
        _zoom = _isAreaMap ? GameSettings.AreaMapZoom : GameSettings.MinimapZoom;
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { Pressed: true } mouseButton || !IsVisibleInTree())
        {
            return;
        }

        if (mouseButton.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown) || !IsZoomTarget())
        {
            return;
        }

        var zoomFactor = mouseButton.ButtonIndex == MouseButton.WheelUp ? ZoomStep : 1f / ZoomStep;
        _zoom = Mathf.Clamp(_zoom * zoomFactor, MinimumZoom, MaximumZoom);
        GameSettings.ChangeMapZoom(_isAreaMap, _zoom);
        GetViewport().SetInputAsHandled();
    }

    private bool IsZoomTarget()
    {
        return _isAreaMap || GetGlobalRect().HasPoint(GetGlobalMousePosition());
    }

    public void ShowZone(Zone zone)
    {
        _zone = zone;
    }

    public override void _Process(double delta)
    {
        if (_zone is null)
        {
            return;
        }

        _zone.Exploration.RevealAround(_player.GlobalPosition);
        if (!IsVisibleInTree())
        {
            return;
        }

        if (_isAreaMap)
        {
            Modulate = new Color(1f, 1f, 1f, GameSettings.AreaMapOpacity);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var area = new Rect2(Vector2.Zero, Size);
        DrawRect(area, BackgroundColor);
        if (_zone is null)
        {
            return;
        }

        var mapSize = new Vector2(_zone.Layout.Width, _zone.Layout.Height) * PixelsPerCell;
        DrawTextureRect(_zone.Exploration.Texture, new Rect2(ToView(Vector2.Zero), mapSize), false);
        DrawLandmarks(_zone);
        DrawEnemies(_zone);
        DrawCircle(ToView(_player.GlobalPosition), PixelsPerCell * 1.1f + 1.5f, Colors.Black);
        DrawCircle(ToView(_player.GlobalPosition), PixelsPerCell * 1.1f, PlayerColor);
        DrawRect(area, BorderColor, false, 2f);
    }

    private Vector2 ToView(Vector2 worldPosition)
    {
        var isFollowingPlayer = _isCenteredOnPlayer || _zoom > 1f;
        var focusPosition = isFollowingPlayer ? _player.GlobalPosition : _zone!.Layout.Bounds.GetCenter();
        return Size / 2f + (worldPosition - focusPosition) / ZoneLayout.CellSize * PixelsPerCell;
    }

    private void DrawLandmarks(Zone zone)
    {
        DrawLandmark(zone, zone.Waypoint, WaypointColor);
        DrawLandmark(zone, zone.Exit, ExitColor);
        DrawLandmark(zone, zone.Fountain, FountainColor);
        DrawLandmark(zone, zone.Workbench, WorkbenchColor);
        DrawLandmark(zone, zone.Stash, StashColor);
        DrawLandmark(zone, zone.MerchantStand, MerchantColor);
        DrawLandmark(zone, zone.TownPortal, TownPortalColor);
        foreach (var mechanic in zone.Mechanics.Where(mechanic => mechanic.IsMarked))
        {
            DrawLandmark(zone, mechanic, mechanic.MarkerColor);
        }

        foreach (var beacon in zone.Beacons.Where(beacon => beacon.IsShown))
        {
            DrawBeacon(beacon);
        }
    }

    private void DrawLandmark(Zone zone, Interactable? landmark, Color color)
    {
        if (landmark is null || !zone.Exploration.IsExplored(ZoneLayout.ToCell(landmark.GlobalPosition)))
        {
            return;
        }

        DrawMarker(landmark, color);
    }

    private void DrawBeacon(MapBeacon beacon)
    {
        var visibleArea = new Rect2(Vector2.Zero, Size).Grow(-BeaconEdgeMargin);
        var center = ToView(beacon.Landmark.GlobalPosition).Clamp(visibleArea.Position, visibleArea.End);
        var radius = PixelsPerCell * 1.5f;
        DrawDiamond(center, radius + 2f, Colors.Black);
        DrawDiamond(center, radius, beacon.Color);
    }

    private void DrawMarker(Interactable landmark, Color color)
    {
        var center = ToView(landmark.GlobalPosition);
        var radius = PixelsPerCell * 1.5f;
        DrawDiamond(center, radius + 2f, Colors.Black);
        DrawDiamond(center, radius, color);
    }

    private void DrawDiamond(Vector2 center, float radius, Color color)
    {
        DrawColoredPolygon(
            [
                center + Vector2.Up * radius, center + Vector2.Right * radius,
                center + Vector2.Down * radius, center + Vector2.Left * radius
            ],
            color);
    }

    private void DrawEnemies(Zone zone)
    {
        foreach (var enemy in _horde.Enemies)
        {
            if (!zone.Exploration.IsExplored(ZoneLayout.ToCell(enemy.GlobalPosition)))
            {
                continue;
            }

            var radius = enemy is Boss or { IsElite: true } ? PixelsPerCell : PixelsPerCell * 0.45f;
            DrawCircle(ToView(enemy.GlobalPosition), radius, EnemyColor);
        }
    }
}
