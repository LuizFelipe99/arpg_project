using ArpgBase.Items;
using Godot;

namespace ArpgBase.Players;

public partial class LootCompanion : Node2D
{
    private const float TargetRadiusTolerance = 1.25f;
    private const float ArrivalTolerance = 2f;

    private static readonly Vector2 ArrivalDirection = new Vector2(-1f, -0.4f).Normalized();

    private readonly HashSet<ulong> _refusedPickups = [];

    private CompanionDefinition _definition = null!;
    private Player _player = null!;
    private LootSpawner _lootSpawner = null!;
    private CompanionSprite _sprite = null!;
    private Pickup? _target;
    private bool _isFollowing;

    public void Initialize(CompanionDefinition definition, Player player, LootSpawner lootSpawner)
    {
        _definition = definition;
        _player = player;
        _lootSpawner = lootSpawner;
        _sprite = new CompanionSprite();
        AddChild(_sprite);
        _sprite.Wear(player.Character.CompanionOutfits.Worn);
        player.Character.CompanionOutfits.Changed += () => _sprite.Wear(player.Character.CompanionOutfits.Worn);
        ReturnToPlayer();
    }

    public void ReturnToPlayer()
    {
        _target = null;
        _isFollowing = false;
        _refusedPickups.Clear();
        GlobalPosition = _player.GlobalPosition + ArrivalDirection * _definition.FollowDistance;
    }

    public override void _PhysicsProcess(double delta)
    {
        var deltaSeconds = (float)delta;
        var previousPosition = GlobalPosition;
        if (GlobalPosition.DistanceTo(_player.GlobalPosition) > _definition.TeleportDistance)
        {
            ReturnToPlayer();
            return;
        }

        _target = ChooseTarget();
        if (_target is null)
        {
            FollowPlayer(deltaSeconds);
        }
        else
        {
            Fetch(_target, deltaSeconds);
        }

        _sprite.Advance(GlobalPosition - previousPosition, deltaSeconds);
    }

    private Pickup? ChooseTarget()
    {
        if (!_player.IsAlive)
        {
            return null;
        }

        if (_target is not null && IsFetchable(_target, _definition.FetchRadius * TargetRadiusTolerance))
        {
            return _target;
        }

        return _lootSpawner.FindCompanionPickups()
            .Where(pickup => IsFetchable(pickup, _definition.FetchRadius))
            .MinBy(pickup => pickup.GlobalPosition.DistanceSquaredTo(GlobalPosition));
    }

    private bool IsFetchable(Pickup pickup, float radius)
    {
        return IsInstanceValid(pickup)
            && pickup.IsInsideTree()
            && !pickup.IsQueuedForDeletion()
            && !_refusedPickups.Contains(pickup.GetInstanceId())
            && pickup.GlobalPosition.DistanceTo(_player.GlobalPosition) <= radius;
    }

    private void Fetch(Pickup pickup, float deltaSeconds)
    {
        _isFollowing = true;
        GlobalPosition = GlobalPosition.MoveToward(pickup.GlobalPosition, _definition.FlySpeed * deltaSeconds);
        if (GlobalPosition.DistanceTo(pickup.GlobalPosition) > _definition.GrabDistance)
        {
            return;
        }

        _target = null;
        var icon = pickup.IconTexture;
        if (!pickup.TryDeliverTo(_player))
        {
            _refusedPickups.Add(pickup.GetInstanceId());
            return;
        }

        _sprite.Carry(icon, _definition.CarrySeconds);
    }

    private void FollowPlayer(float deltaSeconds)
    {
        var offset = GlobalPosition - _player.GlobalPosition;
        var distance = offset.Length();
        if (distance > _definition.FollowDistance + _definition.RestRadius)
        {
            _isFollowing = true;
        }

        if (!_isFollowing || distance <= Mathf.Epsilon)
        {
            _sprite.Deliver();
            return;
        }

        var anchor = _player.GlobalPosition + offset / distance * _definition.FollowDistance;
        var remaining = GlobalPosition.DistanceTo(anchor);
        if (remaining <= ArrivalTolerance)
        {
            _isFollowing = false;
            return;
        }

        var easedStep = remaining * (1f - Mathf.Exp(-_definition.FollowSharpness * deltaSeconds));
        var step = Mathf.Min(easedStep, _definition.FlySpeed * deltaSeconds);
        GlobalPosition = GlobalPosition.MoveToward(anchor, step);
    }
}
