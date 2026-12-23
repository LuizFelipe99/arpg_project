using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public partial class Zone : Node2D
{
    private const int PlainFloorTile = 0;
    private const int FloorVariantCount = 4;
    private const int WallTopTile = 4;
    private const int WallFrontTile = 5;
    private const int PavedTile = 6;
    private const int AtlasTileCount = 7;
    private const float PlainFloorChance = 0.75f;
    private const int OutsideMargin = 14;

    [Export] private PackedScene _torchScene = null!;
    [Export] private PackedScene _houseScene = null!;
    [Export] private PackedScene _poolScene = null!;
    [Export] private PackedScene _fountainScene = null!;
    [Export] private PackedScene _workbenchScene = null!;
    [Export] private PackedScene _stashScene = null!;
    [Export] private PackedScene _merchantScene = null!;
    [Export] private PackedScene _hunterScene = null!;
    [Export] private PackedScene _waypointScene = null!;
    [Export] private PackedScene _portalScene = null!;
    [Export] private PackedScene _townPortalScene = null!;
    [Export] private PackedScene _caveEntranceScene = null!;

    private readonly List<MapMechanicSite> _mechanics = [];
    private readonly List<Portal> _riftPortals = [];

    private Node2D _actors = null!;
    private Node2D _standingProps = null!;
    private Random _random = null!;
    private SceneryDefinition? _scenery;
    private AtmosphereDefinition? _atmosphere;

    public ZoneDefinition Definition { get; private set; } = null!;
    public ZoneLayout Layout { get; private set; } = null!;
    public ExplorationMap Exploration { get; private set; } = null!;
    public Waypoint? Waypoint { get; private set; }
    public Interactable? Exit { get; private set; }
    public Portal? TownPortal { get; private set; }
    public Fountain? Fountain { get; private set; }
    public Interactable? Workbench { get; private set; }
    public Interactable? Stash { get; private set; }
    public Interactable? MerchantStand { get; private set; }
    public Interactable? HunterStand { get; private set; }
    public IReadOnlyList<MapMechanicSite> Mechanics => _mechanics;
    public IReadOnlyList<Portal> RiftPortals => _riftPortals;

    private Rect2I PaintedArea => new Rect2I(0, 0, Layout.Width, Layout.Height).Grow(OutsideMargin);

    public void Build(
        ZoneDefinition definition,
        SceneryDefinition? scenery,
        AtmosphereDefinition? atmosphere,
        Node2D actors,
        Random random)
    {
        Definition = definition;
        _scenery = scenery;
        _atmosphere = atmosphere;
        _random = random;
        Layout = GenerateLayout(definition, random);
        Exploration = new ExplorationMap(Layout, definition.Kind != ZoneKind.Hunt);
        _actors = actors;
        _standingProps = new Node2D { YSortEnabled = true };
        actors.AddChild(_standingProps);
        BuildTiles();
        PaintLiquid();
        PaintScenery();
        var groundLayerCount = GetChildCount();
        PlaceTorches();
        PlaceHouses();
        PlacePools();
        PlaceLandmarks();
        ShadeGround(groundLayerCount);
        FillAir();
    }

    public void Detach()
    {
        _actors.RemoveChild(_standingProps);
        GetParent().RemoveChild(this);
    }

    public void Reattach(Node2D ground)
    {
        ground.AddChild(this);
        _actors.AddChild(_standingProps);
    }

    public void Dismantle()
    {
        _standingProps.QueueFree();
        QueueFree();
    }

    public Interactable OpenExit(ZoneDefinition destination)
    {
        var exitScene = destination.Kind == ZoneKind.Boss ? _caveEntranceScene : _portalScene;
        Exit = PlaceScene<Interactable>(exitScene, _standingProps, ZoneLayout.ToPosition(Layout.ExitCell!.Value));
        ReplaceTexture(Exit, destination.EntranceTexturePath);
        return Exit;
    }

    public void PlaceMechanic(MapMechanicSite site, Vector2I cell)
    {
        site.Position = ZoneLayout.ToPosition(cell);
        _standingProps.AddChild(site);
        _mechanics.Add(site);
    }

    public Portal OpenRiftPortal(Vector2 position, Color color)
    {
        var riftPortal = PlaceScene<Portal>(_portalScene, _standingProps, position);
        riftPortal.Paint(color);
        _riftPortals.Add(riftPortal);
        return riftPortal;
    }

    public void RemoveWaypoint()
    {
        Waypoint?.QueueFree();
        Waypoint = null;
    }

    public Portal OpenTownPortal(Vector2 position)
    {
        CloseTownPortal();
        TownPortal = PlaceScene<Portal>(_townPortalScene, _standingProps, position);
        return TownPortal;
    }

    public void CloseTownPortal()
    {
        TownPortal?.QueueFree();
        TownPortal = null;
    }

    private static ZoneLayout GenerateLayout(ZoneDefinition definition, Random random)
    {
        return definition.Kind switch
        {
            ZoneKind.Town => TownLayoutGenerator.Generate(definition),
            ZoneKind.Boss => BossLayoutGenerator.Generate(definition),
            _ when definition.Layout == MapLayout.Dungeon => HuntLayoutGenerator.Generate(definition, random),
            _ => OpenFieldLayoutGenerator.Generate(definition, random)
        };
    }

    private void BuildTiles()
    {
        var tileLayer = new TileMapLayer { TileSet = CreateTileSet() };
        foreach (var cell in ZoneLayout.EnumerateCells(PaintedArea))
        {
            tileLayer.SetCell(cell, 0, new Vector2I(SelectTile(cell), 0));
        }

        AddChild(tileLayer);
    }

    private void PaintLiquid()
    {
        if (Definition.Liquid is not { } liquid)
        {
            return;
        }

        new LiquidPainter(Layout, liquid, _random).Paint(this);
    }

    private void PaintScenery()
    {
        if (_scenery is null)
        {
            return;
        }

        var standingSprites = new SceneryPainter(Layout, _scenery, _random).Paint(this, _standingProps, PaintedArea);
        var sceneryCuller = new SceneryCuller();
        sceneryCuller.Track(standingSprites);
        AddChild(sceneryCuller);
    }

    private void ShadeGround(int groundLayerCount)
    {
        var shadePainter = new GroundShadePainter(Layout, PaintedArea, Color.FromHtml(Definition.AmbientColor));
        var groundShade = shadePainter.Paint(ShadowCaster.FindIn(_standingProps));
        AddChild(groundShade);
        MoveChild(groundShade, groundLayerCount);
    }

    private void FillAir()
    {
        if (_atmosphere is null)
        {
            return;
        }

        var ambientParticles = new AmbientParticles();
        ambientParticles.Initialize(_atmosphere);
        AddChild(ambientParticles);
    }

    private TileSet CreateTileSet()
    {
        var cellSize = Vector2I.One * ZoneLayout.CellSize;
        var source = new TileSetAtlasSource
        {
            Texture = GD.Load<Texture2D>(Definition.TileTexturePath),
            TextureRegionSize = cellSize
        };
        for (var tileIndex = 0; tileIndex < AtlasTileCount; tileIndex++)
        {
            source.CreateTile(new Vector2I(tileIndex, 0));
        }

        var tileSet = new TileSet { TileSize = cellSize };
        tileSet.AddPhysicsLayer();
        tileSet.AddSource(source, 0);
        AddWallCollision(source, WallTopTile);
        AddWallCollision(source, WallFrontTile);
        return tileSet;
    }

    private static void AddWallCollision(TileSetAtlasSource source, int tileIndex)
    {
        const float halfSize = ZoneLayout.CellSize / 2f;
        var tileData = source.GetTileData(new Vector2I(tileIndex, 0), 0);
        tileData.AddCollisionPolygon(0);
        tileData.SetCollisionPolygonPoints(0, 0,
        [
            new Vector2(-halfSize, -halfSize), new Vector2(halfSize, -halfSize),
            new Vector2(halfSize, halfSize), new Vector2(-halfSize, halfSize)
        ]);
    }

    private int SelectTile(Vector2I cell)
    {
        if (Layout.PavedCells.Contains(cell))
        {
            return PavedTile;
        }

        if (Layout.IsWalkable(cell) || Layout.HiddenBlockedCells.Contains(cell) || Layout.IsLiquid(cell))
        {
            return _random.NextSingle() < PlainFloorChance ? PlainFloorTile : _random.Next(1, FloorVariantCount);
        }

        return Layout.IsWallFront(cell) ? WallFrontTile : WallTopTile;
    }

    private void PlaceTorches()
    {
        var lightColor = Color.FromHtml(Definition.LightColor);
        foreach (var torchCell in Layout.TorchCells)
        {
            var torch = PlaceScene<Node2D>(_torchScene, this, ZoneLayout.ToPosition(torchCell));
            torch.GetNode<PointLight2D>("Light").Color = lightColor;
        }
    }

    private void PlaceHouses()
    {
        foreach (var house in Layout.Houses)
        {
            var frontCenter = new Vector2(house.Position.X + house.Size.X / 2f, house.End.Y) * ZoneLayout.CellSize;
            var houseNode = PlaceScene<Node2D>(_houseScene, _standingProps, frontCenter);
            ReplaceTexture(houseNode, Definition.HouseTexturePath);
            ReplaceWithScenery(houseNode, SelectHouseTexture());
        }
    }

    private void PlacePools()
    {
        if (Definition.Liquid is not null)
        {
            return;
        }

        foreach (var pool in Layout.Pools)
        {
            var center = ((Vector2)pool.Position + (Vector2)pool.Size / 2f) * ZoneLayout.CellSize;
            ReplaceTexture(PlaceScene<Node2D>(_poolScene, this, center), Definition.PoolTexturePath);
        }
    }

    private static void ReplaceTexture(Node2D prop, string? texturePath)
    {
        if (texturePath is null)
        {
            return;
        }

        prop.GetNode<Sprite2D>("Body").Texture = GD.Load<Texture2D>(texturePath);
    }

    private string? SelectHouseTexture()
    {
        return _scenery is { Houses.Count: > 0 }
            ? _random.PickWeighted(_scenery.Houses, house => house.Weight).TexturePath
            : null;
    }

    private void ReplaceWithScenery(Node2D prop, string? texturePath)
    {
        if (_scenery is null || texturePath is null)
        {
            return;
        }

        var body = prop.GetNode<Sprite2D>("Body");
        var bottom = body.Position.Y + body.Texture.GetHeight() * body.Scale.Y / 2f;
        body.Texture = GD.Load<Texture2D>(texturePath);
        body.Scale = Vector2.One * _scenery.PropScale;
        body.Position = new Vector2(body.Position.X, bottom - body.Texture.GetHeight() * body.Scale.Y / 2f);
    }

    private void PlaceLandmarks()
    {
        if (Layout.WaypointCell is { } waypointCell)
        {
            Waypoint = PlaceScene<Waypoint>(_waypointScene, this, ZoneLayout.ToPosition(waypointCell));
        }

        if (Layout.StashCell is { } stashCell)
        {
            Stash = PlaceScene<Interactable>(_stashScene, _standingProps, ZoneLayout.ToPosition(stashCell));
        }

        if (Layout.MerchantCell is { } merchantCell)
        {
            MerchantStand = PlaceScene<Interactable>(
                _merchantScene, _standingProps, ZoneLayout.ToPosition(merchantCell));
        }

        if (Layout.HunterCell is { } hunterCell)
        {
            HunterStand = PlaceScene<Interactable>(_hunterScene, _standingProps, ZoneLayout.ToPosition(hunterCell));
        }

        if (Layout.WorkbenchCell is { } workbenchCell)
        {
            Workbench = PlaceScene<Interactable>(
                _workbenchScene, _standingProps, ZoneLayout.ToPosition(workbenchCell));
            ReplaceWithScenery(Workbench, _scenery?.WorkbenchTexturePath);
        }

        if (Layout.FountainCell is { } fountainCell)
        {
            Fountain = PlaceScene<Fountain>(_fountainScene, _standingProps, ZoneLayout.ToPosition(fountainCell));
        }
    }

    private static TNode PlaceScene<TNode>(PackedScene scene, Node2D parent, Vector2 position) where TNode : Node2D
    {
        var node = scene.Instantiate<TNode>();
        node.Position = position;
        parent.AddChild(node);
        return node;
    }
}
