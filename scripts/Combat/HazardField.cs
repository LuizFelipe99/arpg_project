using ArpgBase.Combat.Hazards;
using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Visuals;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat;

public partial class HazardField : Node2D
{
    public static readonly Color WarningColor = new(1f, 0.25f, 0.12f);
    public static readonly Color SafeColor = new(0.35f, 0.85f, 1f);
    public static readonly Color RockDustColor = new(0.72f, 0.62f, 0.5f);

    private const int MaximumRocks = 8;

    private readonly List<Player> _players = [];
    private readonly List<ActiveHazard> _hazards = [];
    private readonly List<ActiveHazard> _advancingHazards = [];
    private readonly List<HazardRock> _rocks = [];
    private EnemyHorde _horde = null!;

    [Export] private CombatEffects _effects = null!;

    public event Action<IHazard, Element>? Added;

    public CombatEffects Effects => _effects;
    public Element StrikingElement { get; private set; } = Element.Physical;
    public ZoneLayout Layout { get; private set; } = null!;
    public IReadOnlyList<HazardRock> Rocks => _rocks;
    public Player LocalPlayer => _players[0];
    public bool IsWhiteout { get; set; }
    public bool HasLivingBoss => _horde.Boss is { IsAlive: true };

    public bool IsBossVulnerable => _horde.Boss is { IsAlive: true, IsVulnerable: true };

    public override void _Ready()
    {
        Emissive.Register(this);
    }

    public void Watch(EnemyHorde horde)
    {
        _horde = horde;
    }

    public bool HasMinionAt(Vector2 position, float reach)
    {
        return _horde.Enemies.Any(enemy =>
            enemy is not Boss && enemy.IsAlive && enemy.GlobalPosition.DistanceTo(position) <= reach);
    }

    public bool TryCoolBossAt(Vector2 position, float reach)
    {
        return _horde.Boss is { IsAlive: true } boss
            && boss.GlobalPosition.DistanceTo(position) <= reach
            && boss.TryCoolDown();
    }

    public void RegisterPlayer(Player player)
    {
        _players.Add(player);
    }

    public void EnterZone(ZoneLayout layout)
    {
        Layout = layout;
        Clear();
    }

    public void Clear()
    {
        _hazards.Clear();
        _rocks.Clear();
        IsWhiteout = false;
        QueueRedraw();
    }

    public void Add(IHazard hazard, Element element)
    {
        _hazards.Add(new ActiveHazard(hazard, element));
        Added?.Invoke(hazard, element);
    }

    public bool HitPlayersWithin(Vector2 position, float reach, float damage, float slow)
    {
        var hasHit = false;
        foreach (var player in _players)
        {
            if (!player.IsAlive || player.GlobalPosition.DistanceTo(position) > reach)
            {
                continue;
            }

            player.TakeDamage(damage, StrikingElement, slow);
            hasHit = true;
        }

        return hasHit;
    }

    public bool HitPlayers(float damage, float slow, Func<Player, bool> isHit)
    {
        var hasHit = false;
        foreach (var player in _players)
        {
            if (!player.IsAlive || !isHit(player))
            {
                continue;
            }

            player.TakeDamage(damage, StrikingElement, slow);
            hasHit = true;
        }

        return hasHit;
    }

    public void StrikeAndParalyzePlayers(float damage, float paralysisSeconds, Func<Player, bool> isHit)
    {
        foreach (var player in _players.Where(player => player.IsAlive && isHit(player)).ToList())
        {
            player.StrikeAndParalyze(damage, StrikingElement, paralysisSeconds);
        }
    }

    public IEnumerable<Player> FindLivingPlayers()
    {
        return _players.Where(player => player.IsAlive);
    }

    public void PlaceRock(HazardRock rock)
    {
        if (_rocks.Count >= MaximumRocks)
        {
            var oldestRock = _rocks[0];
            _effects.EmitBurst(oldestRock.Position, RockDustColor, 10, oldestRock.Radius * 2f);
            _rocks.RemoveAt(0);
        }

        _rocks.Add(rock);
    }

    public bool HasRock(HazardRock rock) => _rocks.Contains(rock);

    public void ShatterRocks()
    {
        foreach (var rock in _rocks)
        {
            _effects.EmitBurst(rock.Position, RockDustColor, 14, rock.Radius * 3f);
        }

        _rocks.Clear();
    }

    public void PullPlayers(Func<Player, Vector2> velocityOf)
    {
        foreach (var player in _players.Where(player => player.IsAlive))
        {
            player.Pull(velocityOf(player));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_hazards.Count == 0)
        {
            return;
        }

        _advancingHazards.Clear();
        _advancingHazards.AddRange(_hazards);
        foreach (var activeHazard in _advancingHazards)
        {
            StrikingElement = activeHazard.Element;
            if (activeHazard.Hazard.Advance(this, (float)delta))
            {
                _hazards.Remove(activeHazard);
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var activeHazard in _hazards)
        {
            activeHazard.Hazard.Draw(this);
        }
    }

    private readonly record struct ActiveHazard(IHazard Hazard, Element Element);
}
