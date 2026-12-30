using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Interface.Theming;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class MinimapView : Control
{
    private const float ZoomStep = 1.25f;
    private const float MinimumZoom = 0.5f;
    private const float MaximumZoom = 3f;
    private const float ObjectiveMargin = 12f;
    private const float ObjectiveRadius = 8f;

    private static readonly Color BackgroundColor = InterfacePalette.Night with { A = 0.72f };
    private static readonly Color BorderColor = InterfacePalette.Steel;
    private static readonly Color PlayerColor = new(1f, 1f, 1f);
    private static readonly Color EnemyColor = new(1f, 0.3f, 0.3f);
    private static readonly Color WaypointColor = new(0.3f, 0.85f, 1f);
    private static readonly Color ExitColor = new(0.85f, 0.45f, 1f);
    private static readonly Color TownPortalColor = new(0.35f, 0.6f, 1f);
    private static readonly Color MerchantColor = new(0.5f, 0.95f, 0.6f);
    private static readonly Color MarketColor = new(0.45f, 0.65f, 1f);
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

    public ObjectiveMarker? Objective { get; set; }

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
        DrawShape(ShapeTextures.Disc, ToView(_player.GlobalPosition), PixelsPerCell * 1.1f + 1.5f, Colors.Black);
        DrawShape(ShapeTextures.Disc, ToView(_player.GlobalPosition), PixelsPerCell * 1.1f, PlayerColor);
        DrawRect(area, BorderColor, false, 2f);
        DrawObjective();
    }

    private void DrawObjective()
    {
        if (Objective?.FindPosition() is not { } worldPosition)
        {
            return;
        }

        var position = ToView(worldPosition);
        var visibleArea = new Rect2(Vector2.Zero, Size).Grow(-ObjectiveMargin);
        if (visibleArea.HasPoint(position))
        {
            DrawArc(position, ObjectiveRadius + 1f, 0f, Mathf.Tau, 24, Colors.Black, 5f, true);
            DrawArc(position, ObjectiveRadius + 1f, 0f, Mathf.Tau, 24, ObjectiveMarker.MarkerColor, 2.5f, true);
            return;
        }

        var edgePosition = position.Clamp(visibleArea.Position, visibleArea.End);
        var direction = (Size / 2f).DirectionTo(position);
        DrawArrow(edgePosition, direction, ObjectiveRadius + 3f, Colors.Black);
        DrawArrow(edgePosition, direction, ObjectiveRadius, ObjectiveMarker.MarkerColor);
    }

    private void DrawArrow(Vector2 center, Vector2 direction, float radius, Color color)
    {
        var side = direction.Orthogonal() * radius * 0.8f;
        var back = center - direction * radius * 0.7f;
        DrawColoredPolygon([center + direction * radius, back + side, back - side], color);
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
        DrawLandmark(zone, zone.MarketStand, MarketColor);
        DrawLandmark(zone, zone.TownPortal, TownPortalColor);
        foreach (var mechanic in zone.Mechanics.Where(IsStillInWorld).Where(mechanic => mechanic.IsMarked))
        {
            DrawMarker(mechanic.GlobalPosition, mechanic.MarkerColor);
        }

        foreach (var riftPortal in zone.RiftPortals.Where(IsStillInWorld))
        {
            DrawMarker(riftPortal.GlobalPosition, riftPortal.PortalColor);
        }
    }

    private static bool IsStillInWorld(GodotObject landmark) => GodotObject.IsInstanceValid(landmark) && !landmark.IsQueuedForDeletion();

    private void DrawLandmark(Zone zone, Interactable? landmark, Color color)
    {
        if (landmark is null || !zone.Exploration.IsExplored(ZoneLayout.ToCell(landmark.GlobalPosition)))
        {
            return;
        }

        DrawMarker(landmark.GlobalPosition, color);
    }

    private void DrawMarker(Vector2 worldPosition, Color color)
    {
        var center = ToView(worldPosition);
        var radius = PixelsPerCell * 1.5f;
        DrawShape(ShapeTextures.Diamond, center, radius + 2f, Colors.Black);
        DrawShape(ShapeTextures.Diamond, center, radius, color);
    }

    private void DrawShape(Texture2D shape, Vector2 center, float radius, Color color)
    {
        var size = new Vector2(radius * 2f, radius * 2f);
        DrawTextureRect(shape, new Rect2(center - size / 2f, size), false, color);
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
            DrawShape(ShapeTextures.Disc, ToView(enemy.GlobalPosition), radius, EnemyColor);
        }
    }
}
