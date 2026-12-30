using ArpgBase.Combat;
using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies;

public partial class EnemyHorde : Node2D
{
    private const float SeparationDistance = 40f;
    private const float SeparationStrength = 130f;
    private const float BodyClearance = 15f;
    private const float AlertRadius = 260f;
    private const float DeathBlastDelay = 0.9f;
    private const float DeathBlastDamageMultiplier = 1.5f;
    private const int AwakeningDistance = 9;
    private const int PursuitDistance = 30;
    private const float GridCellSize = 96f;
    private const float AnimationScreenMargin = 160f;
    private const float DecoyNoticeDistance = 220f;

    private readonly List<Enemy> _enemies = [];
    private readonly List<Enemy> _enemiesOnScreen = [];
    private readonly List<IEnemyTarget> _targets = [];
    private readonly List<IDecoy> _decoys = [];
    private readonly List<TargetSighting> _aliveTargets = [];
    private readonly List<Enemy> _awakeEnemies = [];
    private readonly Dictionary<Vector2I, List<Vector2>> _positionsByCell = [];
    private readonly EnemyGrid _grid = new(GridCellSize);
    private readonly EnemyNetworkIndex _networkIndex = new();

    [Export] private PackedScene _enemyScene = null!;
    [Export] private PackedScene _bossScene = null!;
    [Export] private PackedScene _trainingDummyScene = null!;
    [Export] private HazardField _hazards = null!;
    [Export] private EnemyGroundMarks _groundMarks = null!;
    [Export] private EnemyHealthBars _healthBars = null!;

    private ZoneLayout _layout = null!;
    private FlowField _flowField = null!;
    private List<Vector2I> _lastTargetCells = [];
    private int _lastNetworkId;
    private float _groupHealthMultiplier = 1f;

    public event Action<Enemy, DamageHit>? EnemyDamaged;
    public event Action<Enemy, DamageHit>? EnemyDied;
    public event Action<Enemy, DamageHit>? EnemyHitReported;
    public event Action<Enemy, StatusApplication>? EnemyStatusReported;
    public event Action<Enemy, Vector2, float>? EnemyDragReported;
    public event Action<Enemy, Vector2>? EnemyShot;
    public event Action<string>? BossAnnounced;
    public event Action<Enemy>? MinionSummoned;

    public IReadOnlyList<Enemy> Enemies => _enemies;
    public Boss? Boss => _enemies.OfType<Boss>().FirstOrDefault();
    public bool IsMirroringAuthority { get; private set; }

    public void RegisterTarget(IEnemyTarget target)
    {
        if (_targets.Contains(target))
        {
            return;
        }

        _targets.Add(target);
    }

    public void UnregisterTarget(IEnemyTarget target)
    {
        _targets.Remove(target);
    }

    public void RegisterDecoy(IDecoy decoy)
    {
        _decoys.Add(decoy);
    }

    public void UnregisterDecoy(IDecoy decoy)
    {
        _decoys.Remove(decoy);
    }

    public int CountDecoys(Player summoner)
    {
        return _decoys.Count(decoy => decoy.Summoner == summoner && decoy.CanBeTargeted);
    }

    public void MirrorAuthority()
    {
        IsMirroringAuthority = true;
        foreach (var enemy in _enemies)
        {
            enemy.BecomeReplica();
        }
    }

    public void ClaimAuthority()
    {
        IsMirroringAuthority = false;
        foreach (var enemy in _enemies)
        {
            enemy.ClaimAuthority();
        }
    }

    public Enemy? FindByNetworkId(int networkId)
    {
        return _networkIndex.Find(_enemies, networkId);
    }

    public void ScaleHealthForGroup(float multiplier)
    {
        _groupHealthMultiplier = multiplier;
        foreach (var enemy in _enemies)
        {
            enemy.ScaleHealthForGroup(multiplier);
        }
    }

    public Enemy SpawnReplica(EnemySpawn spawn, int networkId)
    {
        var enemy = Spawn(spawn);
        enemy.NetworkId = networkId;
        enemy.BecomeReplica();
        return enemy;
    }

    public void Dismiss(Enemy enemy)
    {
        if (!_enemies.Remove(enemy))
        {
            return;
        }

        _grid.MarkDirty();
        enemy.QueueFree();
    }

    public void ReplayShot(Enemy enemy, Vector2 direction)
    {
        AddOrb(enemy, direction);
    }

    public void EnterZone(ZoneLayout layout)
    {
        Clear();
        _layout = layout;
        _flowField = new FlowField(layout);
        _lastTargetCells = [];
    }

    public List<Enemy> DetachEnemies()
    {
        var detachedEnemies = _enemies.ToList();
        foreach (var enemy in detachedEnemies)
        {
            RemoveChild(enemy);
        }

        _enemies.Clear();
        _grid.MarkDirty();
        return detachedEnemies;
    }

    public void AttachEnemies(IEnumerable<Enemy> enemies)
    {
        foreach (var enemy in enemies)
        {
            _enemies.Add(enemy);
            AddChild(enemy);
        }

        _grid.MarkDirty();
    }

    public Enemy Spawn(EnemySpawn spawn)
    {
        return Add(_enemyScene.Instantiate<Enemy>(), spawn);
    }

    public Enemy SpawnReinforcement(EnemySpawn spawn)
    {
        var enemy = Spawn(spawn);
        enemy.IsAwake = true;
        MinionSummoned?.Invoke(enemy);
        return enemy;
    }

    public Boss SpawnBoss(EnemySpawn spawn)
    {
        var boss = Add(_bossScene.Instantiate<Boss>(), spawn);
        boss.FindTargetsNear = reach => _targets
            .Where(target => target.CanBeTargeted && target.GlobalPosition.DistanceTo(boss.GlobalPosition) <= reach)
            .ToList();
        boss.Announced += message => BossAnnounced?.Invoke(message);
        boss.MinionSummoned += minion => MinionSummoned?.Invoke(minion);
        return boss;
    }

    public TrainingDummy SpawnTrainingDummy(EnemySpawn spawn)
    {
        return Add(_trainingDummyScene.Instantiate<TrainingDummy>(), spawn);
    }

    public void ClearMinions()
    {
        var boss = Boss;
        foreach (var enemy in _enemies.Where(enemy => enemy != boss).ToList())
        {
            _enemies.Remove(enemy);
            enemy.QueueFree();
        }

        _grid.MarkDirty();
    }

    public bool HasClearPath(Vector2 origin, Vector2 destination, float clearance)
    {
        return _layout.HasClearPath(origin, destination, clearance);
    }

    public List<Enemy> FindWithin(Vector2 position, float radius)
    {
        var results = new List<Enemy>();
        _grid.FindWithin(_enemies, position, radius, results);
        return results;
    }

    public override void _Ready()
    {
        _hazards.Watch(this);
        _groundMarks.Display(_enemiesOnScreen);
        _healthBars.Display(_enemiesOnScreen);
    }

    public override void _Process(double delta)
    {
        var visibleArea = FindVisibleArea().Grow(AnimationScreenMargin);
        _enemiesOnScreen.Clear();
        foreach (var enemy in _enemies)
        {
            if (!visibleArea.HasPoint(enemy.GlobalPosition))
            {
                continue;
            }

            enemy.Animate((float)delta);
            if (enemy.Visible)
            {
                _enemiesOnScreen.Add(enemy);
            }
        }

        _groundMarks.QueueRedraw();
        _healthBars.QueueRedraw();
    }

    private Rect2 FindVisibleArea()
    {
        var screenToWorld = GetViewport().GetCanvasTransform().AffineInverse();
        return screenToWorld * GetViewport().GetVisibleRect();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsMirroringAuthority)
        {
            AdvanceReplicas((float)delta);
            return;
        }

        CollectAliveTargets();
        if (_enemies.Count == 0 || _aliveTargets.Count == 0)
        {
            return;
        }

        RefreshFlowField();
        AdvanceStatuses((float)delta);
        GroupAwakeEnemies();
        foreach (var enemy in SnapshotAwakeEnemies())
        {
            var position = enemy.GlobalPosition;
            var sighting = FindTarget(enemy, position);
            enemy.Advance(sighting.Target, CalculateSteering(position, sighting.Position), (float)delta);
        }
    }

    private TEnemy Add<TEnemy>(TEnemy enemy, EnemySpawn spawn) where TEnemy : Enemy
    {
        enemy.Initialize(spawn);
        enemy.ScaleHealthForGroup(_groupHealthMultiplier);
        enemy.NetworkId = ++_lastNetworkId;
        enemy.Damaged += HandleEnemyDamaged;
        enemy.Died += HandleEnemyDeath;
        enemy.ShotFired += LaunchOrb;
        enemy.HitReported += (damagedEnemy, hit) => EnemyHitReported?.Invoke(damagedEnemy, hit);
        enemy.StatusReported += (affectedEnemy, status) => EnemyStatusReported?.Invoke(affectedEnemy, status);
        enemy.DragReported += (draggedEnemy, destination, speed) =>
            EnemyDragReported?.Invoke(draggedEnemy, destination, speed);
        _enemies.Add(enemy);
        _grid.MarkDirty();
        AddChild(enemy);
        return enemy;
    }

    private void AdvanceReplicas(float elapsedSeconds)
    {
        foreach (var enemy in _enemies.ToList())
        {
            enemy.AdvanceStatus(elapsedSeconds);
            enemy.AdvanceReplica(elapsedSeconds);
        }
    }

    private void AdvanceStatuses(float elapsedSeconds)
    {
        foreach (var enemy in SnapshotAwakeEnemies())
        {
            enemy.AdvanceStatus(elapsedSeconds);
        }
    }

    private List<Enemy> SnapshotAwakeEnemies()
    {
        _awakeEnemies.Clear();
        foreach (var enemy in _enemies)
        {
            if (enemy.IsAwake)
            {
                _awakeEnemies.Add(enemy);
            }
        }

        return _awakeEnemies;
    }

    private void CollectAliveTargets()
    {
        _aliveTargets.Clear();
        foreach (var target in _targets)
        {
            if (target.CanBeTargeted)
            {
                _aliveTargets.Add(new TargetSighting(target, target.GlobalPosition));
            }
        }
    }

    private TargetSighting FindTarget(Enemy enemy, Vector2 position)
    {
        if (enemy.Provoker is { } provoker)
        {
            return FindNearestTarget(provoker.GlobalPosition);
        }

        var sighting = FindNearestTarget(position);
        return FindNoticedDecoy(enemy, position, sighting.Position) ?? sighting;
    }

    private TargetSighting? FindNoticedDecoy(Enemy enemy, Vector2 position, Vector2 targetPosition)
    {
        if (_decoys.Count == 0 || enemy.IgnoresDecoys)
        {
            return null;
        }

        var noticeDistance = Mathf.Min(DecoyNoticeDistance, position.DistanceTo(targetPosition));
        TargetSighting? noticedDecoy = null;
        foreach (var decoy in _decoys)
        {
            var decoyPosition = decoy.GlobalPosition;
            var distance = decoyPosition.DistanceTo(position);
            if (!decoy.CanBeTargeted || distance >= noticeDistance)
            {
                continue;
            }

            noticedDecoy = new TargetSighting(decoy, decoyPosition);
            noticeDistance = distance;
        }

        return noticedDecoy;
    }

    private TargetSighting FindNearestTarget(Vector2 position)
    {
        var nearestTarget = _aliveTargets[0];
        var nearestDistance = nearestTarget.Position.DistanceSquaredTo(position);
        for (var targetIndex = 1; targetIndex < _aliveTargets.Count; targetIndex++)
        {
            var distance = _aliveTargets[targetIndex].Position.DistanceSquaredTo(position);
            if (distance < nearestDistance)
            {
                nearestTarget = _aliveTargets[targetIndex];
                nearestDistance = distance;
            }
        }

        return nearestTarget;
    }

    private static Vector2I GetSeparationCell(Vector2 position)
    {
        return (Vector2I)(position / SeparationDistance).Floor();
    }

    private void Clear()
    {
        foreach (var enemy in _enemies)
        {
            enemy.QueueFree();
        }

        _enemies.Clear();
        _grid.MarkDirty();
        _positionsByCell.Clear();
        foreach (var fallenBody in GetChildren().OfType<FallenBody>())
        {
            fallenBody.QueueFree();
        }
    }

    private void HandleEnemyDamaged(Enemy enemy, DamageHit hit)
    {
        AlertAllies(enemy);
        EnemyDamaged?.Invoke(enemy, hit);
    }

    private void AlertAllies(Enemy enemy)
    {
        if (enemy.HasAlertedAllies)
        {
            return;
        }

        enemy.HasAlertedAllies = true;
        foreach (var ally in FindWithin(enemy.Center, AlertRadius))
        {
            ally.IsAwake = true;
        }
    }

    private void HandleEnemyDeath(Enemy enemy, DamageHit hit)
    {
        _enemies.Remove(enemy);
        EnemyDied?.Invoke(enemy, hit);
        if (enemy.CreateFallenBody() is { } fallenBody)
        {
            CallDeferred(Node.MethodName.AddChild, fallenBody);
        }

        if (enemy.DeathBlastRadius <= 0f)
        {
            return;
        }

        _hazards.Add(new BlastHazard(
            enemy.GlobalPosition,
            enemy.DeathBlastRadius,
            DeathBlastDelay,
            enemy.AttackDamage * DeathBlastDamageMultiplier), enemy.Definition.AttackElement);
    }

    private void LaunchOrb(Enemy enemy, Vector2 direction)
    {
        AddOrb(enemy, direction);
        EnemyShot?.Invoke(enemy, direction);
    }

    private void AddOrb(Enemy enemy, Vector2 direction)
    {
        _hazards.Add(new OrbHazard(
            enemy.GlobalPosition,
            direction * enemy.Definition.ProjectileSpeed,
            enemy.AttackDamage,
            enemy.Definition.SlowOnHit,
            Color.FromHtml(enemy.Definition.ProjectileColor)), enemy.Definition.AttackElement);
    }

    private void RefreshFlowField()
    {
        if (HaveSameCells(_aliveTargets, _lastTargetCells))
        {
            return;
        }

        _lastTargetCells = _aliveTargets.Select(target => ZoneLayout.ToCell(target.Position)).ToList();
        _flowField.Rebuild(_lastTargetCells, PursuitDistance);
        foreach (var enemy in _enemies)
        {
            enemy.IsAwake = ShouldStayAwake(enemy);
        }
    }

    private static bool HaveSameCells(List<TargetSighting> targets, List<Vector2I> cells)
    {
        if (targets.Count != cells.Count)
        {
            return false;
        }

        for (var targetIndex = 0; targetIndex < targets.Count; targetIndex++)
        {
            if (ZoneLayout.ToCell(targets[targetIndex].Position) != cells[targetIndex])
            {
                return false;
            }
        }

        return true;
    }

    private bool ShouldStayAwake(Enemy enemy)
    {
        var distance = _flowField.GetDistance(ZoneLayout.ToCell(enemy.GlobalPosition));
        return distance <= AwakeningDistance || (enemy.IsAwake && distance != FlowField.Unreachable);
    }

    private EnemySteering CalculateSteering(Vector2 position, Vector2 targetPosition)
    {
        var cell = ZoneLayout.ToCell(position);
        var separation = CalculateSeparation(position);
        var isAwayFromWalls = _layout.IsOpenAround(cell);
        if (_layout.HasClearPath(position, targetPosition, BodyClearance))
        {
            return new EnemySteering(
                targetPosition, position.DirectionTo(targetPosition), separation, true, isAwayFromWalls);
        }

        var nextPosition = ZoneLayout.ToPosition(_flowField.GetNextCell(cell));
        return new EnemySteering(
            targetPosition, position.DirectionTo(nextPosition), separation, false, isAwayFromWalls);
    }

    private void GroupAwakeEnemies()
    {
        foreach (var cellPositions in _positionsByCell.Values)
        {
            cellPositions.Clear();
        }

        foreach (var enemy in _enemies)
        {
            if (!enemy.IsAwake)
            {
                continue;
            }

            var position = enemy.GlobalPosition;
            var cell = GetSeparationCell(position);
            if (!_positionsByCell.TryGetValue(cell, out var cellPositions))
            {
                cellPositions = [];
                _positionsByCell[cell] = cellPositions;
            }

            cellPositions.Add(position);
        }
    }

    private Vector2 CalculateSeparation(Vector2 position)
    {
        var separation = Vector2.Zero;
        var centerCell = GetSeparationCell(position);
        for (var columnOffset = -1; columnOffset <= 1; columnOffset++)
        {
            for (var rowOffset = -1; rowOffset <= 1; rowOffset++)
            {
                separation += CalculateCellRepulsion(position, centerCell + new Vector2I(columnOffset, rowOffset));
            }
        }

        return separation.LimitLength(1f) * SeparationStrength;
    }

    private Vector2 CalculateCellRepulsion(Vector2 position, Vector2I cell)
    {
        if (!_positionsByCell.TryGetValue(cell, out var neighborPositions))
        {
            return Vector2.Zero;
        }

        var repulsion = Vector2.Zero;
        foreach (var neighborPosition in neighborPositions)
        {
            var offset = position - neighborPosition;
            var distance = offset.Length();
            if (distance is <= 0.01f or >= SeparationDistance)
            {
                continue;
            }

            repulsion += offset / distance * (1f - distance / SeparationDistance);
        }

        return repulsion;
    }

    private readonly record struct TargetSighting(IEnemyTarget Target, Vector2 Position);
}
