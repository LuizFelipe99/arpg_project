using ArpgBase.Combat.Hazards;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat;

public partial class HazardField : Node2D
{
    public static readonly Color WarningColor = new(1f, 0.25f, 0.12f);
    public static readonly Color SafeColor = new(0.35f, 0.85f, 1f);

    private readonly List<Player> _players = [];
    private readonly List<IHazard> _hazards = [];

    [Export] private CombatEffects _effects = null!;

    public event Action<IHazard>? Added;

    public CombatEffects Effects => _effects;
    public ZoneLayout Layout { get; private set; } = null!;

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
        QueueRedraw();
    }

    public void Add(IHazard hazard)
    {
        _hazards.Add(hazard);
        Added?.Invoke(hazard);
    }

    public bool HitPlayers(float damage, float slow, Func<Player, bool> isHit)
    {
        var hitPlayers = _players.Where(player => player.IsAlive && isHit(player)).ToList();
        foreach (var player in hitPlayers)
        {
            player.TakeDamage(damage, slow);
        }

        return hitPlayers.Count > 0;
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

        foreach (var hazard in _hazards.ToList())
        {
            if (hazard.Advance(this, (float)delta))
            {
                _hazards.Remove(hazard);
            }
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var hazard in _hazards)
        {
            hazard.Draw(this);
        }
    }
}
