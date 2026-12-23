using ArpgBase.Combat;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public partial class ZoneNavigator : Node
{
    private static readonly Vector2 WaypointArrivalOffset = new(0f, 52f);

    [Export] private PackedScene _zoneScene = null!;
    [Export] private Node2D _ground = null!;
    [Export] private Node2D _actors = null!;
    [Export] private CanvasModulate _ambientLight = null!;
    [Export] private LootSpawner _lootSpawner = null!;
    [Export] private EnemyHorde _horde = null!;
    [Export] private CombatDirector _combatDirector = null!;
    [Export] private CombatEffects _effects = null!;
    [Export] private HazardField _hazards = null!;

    private GameCatalog _catalog = null!;
    private Player _player = null!;
    private ZonePopulator _populator = null!;
    private Random _random = null!;
    private SuspendedZone? _suspendedZone;

    public event Action<Zone>? ZoneBuilt;
    public event Action<Zone>? ZoneEntered;

    public Zone CurrentZone { get; private set; } = null!;
    public ZoneDefinition? SuspendedDefinition => _suspendedZone?.Zone.Definition;
    public Zone? ZoneBehindPortal => _suspendedZone?.Zone;
    public Vector2? SuspendedPlayerPosition => _suspendedZone?.PlayerPosition;
    public ZoneVisit CurrentVisit { get; private set; } = null!;
    public IReadOnlyList<Enemy> SuspendedEnemies => _suspendedZone?.Enemies ?? [];

    public void Initialize(GameCatalog catalog, Player player, Random random)
    {
        _catalog = catalog;
        _player = player;
        _random = random;
        _populator = new ZonePopulator(catalog, _horde, _hazards, random);
    }

    public void Enter(
        ZoneDefinition definition,
        bool isArrivingAtWaypoint,
        ZoneVisit? visit = null,
        Vector2? arrivalPosition = null)
    {
        LeaveCurrentZone();
        if (!definition.IsTown)
        {
            DiscardSuspendedZone();
        }

        CurrentVisit = visit ?? new ZoneVisit(_random.Next(), _player.Character.World.Difficulty);
        var zone = _zoneScene.Instantiate<Zone>();
        _ground.AddChild(zone);
        zone.Build(
            definition,
            _catalog.FindScenery(definition),
            _catalog.FindAtmosphere(definition),
            _actors,
            new Random(CurrentVisit.Seed));
        Activate(zone);
        PopulateUnlessMirrored(zone);
        ZoneBuilt?.Invoke(zone);
        PlacePlayer(zone, arrivalPosition ?? FindArrivalPosition(zone.Layout, isArrivingAtWaypoint));
    }

    public void EnterTownThroughPortal(ZoneDefinition town)
    {
        _suspendedZone = new SuspendedZone(
            CurrentZone, CurrentVisit, _horde.DetachEnemies(), _lootSpawner.DetachPickups(), _player.GlobalPosition);
        CurrentZone.Detach();
        Enter(town, true);
    }

    public void ReturnThroughPortal()
    {
        if (_suspendedZone is not { } suspendedZone)
        {
            return;
        }

        _suspendedZone = null;
        LeaveCurrentZone();
        suspendedZone.Zone.Reattach(_ground);
        suspendedZone.Zone.CloseTownPortal();
        CurrentVisit = suspendedZone.Visit;
        Activate(suspendedZone.Zone);
        _horde.AttachEnemies(suspendedZone.Enemies);
        _lootSpawner.AttachPickups(suspendedZone.Pickups);
        PlacePlayer(suspendedZone.Zone, suspendedZone.PlayerPosition);
    }

    public void DismissSuspendedEnemy(Enemy enemy)
    {
        if (_suspendedZone?.Enemies.Remove(enemy) != true)
        {
            return;
        }

        enemy.QueueFree();
    }

    public override void _ExitTree()
    {
        DiscardSuspendedZone();
    }

    private static Vector2 FindArrivalPosition(ZoneLayout layout, bool isArrivingAtWaypoint)
    {
        return isArrivingAtWaypoint && layout.WaypointCell is { } waypointCell
            ? ZoneLayout.ToPosition(waypointCell) + WaypointArrivalOffset
            : ZoneLayout.ToPosition(layout.EntryCell);
    }

    private void Activate(Zone zone)
    {
        CurrentZone = zone;
        _ambientLight.Color = Color.FromHtml(zone.Definition.AmbientColor);
        _player.AdaptLight(_ambientLight.Color, zone.Definition.HeroLightEnergy);
        _horde.EnterZone(zone.Layout);
        _hazards.EnterZone(zone.Layout);
    }

    private void PopulateUnlessMirrored(Zone zone)
    {
        if (!CurrentVisit.ShouldPopulate(zone.Definition))
        {
            return;
        }

        _populator.Populate(zone, CurrentVisit.Difficulty, CurrentVisit.Rift?.IsTormented == true);
    }

    private void PlacePlayer(Zone zone, Vector2 position)
    {
        _player.Camera.ConfigureLimits(zone.Layout.Bounds);
        _player.IsInTown = zone.Definition.IsTown;
        _player.ArriveAt(position);
        ZoneEntered?.Invoke(zone);
    }

    private void LeaveCurrentZone()
    {
        if (CurrentZone is not null && CurrentZone != _suspendedZone?.Zone)
        {
            CurrentZone.Dismantle();
        }

        _lootSpawner.Clear();
        _combatDirector.Clear();
        _effects.Clear();
    }

    public void DiscardSuspendedZone()
    {
        if (_suspendedZone is null)
        {
            return;
        }

        _suspendedZone.Zone.Dismantle();
        foreach (var abandonedNode in _suspendedZone.Enemies.Concat(_suspendedZone.Pickups))
        {
            abandonedNode.QueueFree();
        }

        _suspendedZone = null;
    }

    private sealed record SuspendedZone(
        Zone Zone,
        ZoneVisit Visit,
        List<Enemy> Enemies,
        IReadOnlyList<Node> Pickups,
        Vector2 PlayerPosition);
}
