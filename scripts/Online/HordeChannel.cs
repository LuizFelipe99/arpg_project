using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Online;

public partial class HordeChannel : Node
{
    private const int LeaderId = 1;
    private const int PhysicsFramesPerSnapshot = 3;
    private const int SnapshotTransferChannel = 2;

    private GameRoom _room = null!;
    private EnemyHorde _horde = null!;
    private GameCatalog _catalog = null!;
    private Player _player = null!;
    private HordeRole _role = HordeRole.Local;
    private int _expeditionId;
    private DifficultyDefinition _difficulty = null!;
    private int _allyStrikerId;

    private TownPresence Presence => _room.Presence;
    private int SenderId => Multiplayer.GetRemoteSenderId();
    private bool IsLeading => _role == HordeRole.Host && _room.IsHost;
    private bool IsMirroring => _role == HordeRole.Replica && _room.IsGuest;

    public void Initialize(GameRoom room, EnemyHorde horde, GameCatalog catalog, Player player)
    {
        _room = room;
        _horde = horde;
        _catalog = catalog;
        _player = player;
        _difficulty = catalog.Difficulties[0];
        Presence.RemotePlayerArrived += TrackRemotePlayer;
        Presence.RemotePlayerDeparted += (_, remotePlayer) => horde.UnregisterTarget(remotePlayer);
        horde.EnemyDied += ReportDeath;
        horde.EnemyHitReported += ReportAllyHit;
        horde.EnemyShot += ReportShot;
        room.Closing += TakeOverHorde;
    }

    public void EnterZone(HordeRole role, int expeditionId, DifficultyDefinition difficulty)
    {
        _role = role;
        _expeditionId = expeditionId;
        _difficulty = difficulty;
        RefreshRemoteTargets();
        if (role != HordeRole.Replica)
        {
            _horde.ClaimAuthority();
            SendRosterToNearbyMembers();
            return;
        }

        _horde.MirrorHost();
        RpcId(LeaderId, MethodName.ReceiveRosterRequest, expeditionId);
    }

    public override void _PhysicsProcess(double delta)
    {
        var isSnapshotFrame = Engine.GetPhysicsFrames() % PhysicsFramesPerSnapshot == 0;
        if (!IsLeading || !isSnapshotFrame || Presence.NearbyPlayers.Count == 0)
        {
            return;
        }

        var awakeEnemies = _horde.Enemies.Where(enemy => enemy.IsAwake && enemy.IsAlive).ToList();
        if (awakeEnemies.Count == 0)
        {
            return;
        }

        var networkIds = awakeEnemies.Select(enemy => enemy.NetworkId).ToArray();
        var positions = awakeEnemies.Select(enemy => enemy.GlobalPosition).ToArray();
        var healths = awakeEnemies.Select(enemy => enemy.Health).ToArray();
        var attackCounts = awakeEnemies.Select(enemy => enemy.AttackCount).ToArray();
        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(memberId, MethodName.ReceiveSnapshot, networkIds, positions, healths, attackCounts);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveRosterRequest(int expeditionId)
    {
        if (!IsLeading || expeditionId != _expeditionId || !_room.MemberNames.ContainsKey(SenderId))
        {
            return;
        }

        SendRoster(SenderId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveReplica(
        int expeditionId,
        int networkId,
        string definitionId,
        int level,
        bool isElite,
        Vector2 position,
        float health,
        int attackCount)
    {
        var isValid = position.IsFinite() && float.IsFinite(health);
        if (!IsMirroringFromLeader(expeditionId) || !isValid)
        {
            return;
        }

        var replica = _horde.FindByNetworkId(networkId)
            ?? CreateReplica(networkId, definitionId, level, isElite, position);
        if (replica is null)
        {
            return;
        }

        replica.SettleMirroredAttacks(attackCount);
        replica.Mirror(new EnemyReplicaState(position, health, attackCount));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveRosterEnd(int expeditionId, int[] aliveNetworkIds)
    {
        if (!IsMirroringFromLeader(expeditionId))
        {
            return;
        }

        var aliveIds = aliveNetworkIds.ToHashSet();
        foreach (var enemy in _horde.Enemies.Where(enemy => !aliveIds.Contains(enemy.NetworkId)).ToList())
        {
            _horde.Dismiss(enemy);
        }
    }

    [Rpc(
        MultiplayerApi.RpcMode.AnyPeer,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered,
        TransferChannel = SnapshotTransferChannel)]
    private void ReceiveSnapshot(int[] networkIds, Vector2[] positions, float[] healths, int[] attackCounts)
    {
        var hasMatchingLengths = networkIds.Length == positions.Length
            && networkIds.Length == healths.Length
            && networkIds.Length == attackCounts.Length;
        if (SenderId != LeaderId || !IsMirroring || !hasMatchingLengths)
        {
            return;
        }

        for (var index = 0; index < networkIds.Length; index++)
        {
            var isValid = positions[index].IsFinite() && float.IsFinite(healths[index]);
            if (!isValid || _horde.FindByNetworkId(networkIds[index]) is not { } replica)
            {
                continue;
            }

            replica.Mirror(new EnemyReplicaState(positions[index], healths[index], attackCounts[index]));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveDeath(int networkId, int killerId)
    {
        if (SenderId != LeaderId || !IsMirroring || _horde.FindByNetworkId(networkId) is not { } replica)
        {
            return;
        }

        var isOwnKill = killerId == Multiplayer.GetUniqueId();
        replica.Collapse(new DamageHit(0f, false, Vector2.Zero, _player, Element.Physical, IsFromAlly: !isOwnKill));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveAllyHit(
        int networkId, float amount, bool isCritical, Vector2 direction, int element, bool isPeriodic)
    {
        var isValid = float.IsFinite(amount) && amount >= 0f && direction.IsFinite()
            && Enum.IsDefined((Element)element);
        if (!IsLeading || !isValid || !Presence.NearbyPlayers.ContainsKey(SenderId))
        {
            return;
        }

        if (_horde.FindByNetworkId(networkId) is not { IsAlive: true } enemy)
        {
            return;
        }

        _allyStrikerId = SenderId;
        enemy.TakeDamage(
            new DamageHit(amount, isCritical, direction, _player, (Element)element, isPeriodic, IsFromAlly: true));
        _allyStrikerId = 0;
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveStrike(float amount, float slow)
    {
        var isValid = float.IsFinite(amount) && amount >= 0f && float.IsFinite(slow);
        if (SenderId != LeaderId || !IsMirroring || !isValid)
        {
            return;
        }

        _player.TakeDamage(amount, Mathf.Clamp(slow, 0f, 1f));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveShot(int networkId, Vector2 direction)
    {
        var isValid = direction.IsFinite() && !direction.IsZeroApprox();
        if (SenderId != LeaderId || !IsMirroring || !isValid)
        {
            return;
        }

        if (_horde.FindByNetworkId(networkId) is not { } replica)
        {
            return;
        }

        _horde.ReplayShot(replica, direction.Normalized());
    }

    private bool IsMirroringFromLeader(int expeditionId)
    {
        return SenderId == LeaderId && IsMirroring && expeditionId == _expeditionId;
    }

    private Enemy? CreateReplica(int networkId, string definitionId, int level, bool isElite, Vector2 position)
    {
        if (_catalog.FindEnemy(definitionId) is not { } definition)
        {
            return null;
        }

        var spawn = new EnemySpawn(definition, Math.Max(1, level), isElite, position, _difficulty);
        return _horde.SpawnReplica(spawn, networkId);
    }

    private void SendRosterToNearbyMembers()
    {
        if (!IsLeading)
        {
            return;
        }

        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            SendRoster(memberId);
        }
    }

    private void SendRoster(int memberId)
    {
        var aliveEnemies = _horde.Enemies.Where(enemy => enemy.IsAlive).ToList();
        foreach (var enemy in aliveEnemies)
        {
            RpcId(
                memberId,
                MethodName.ReceiveReplica,
                _expeditionId,
                enemy.NetworkId,
                enemy.Definition.Id,
                enemy.Level,
                enemy.IsElite,
                enemy.GlobalPosition,
                enemy.Health,
                enemy.AttackCount);
        }

        var aliveNetworkIds = aliveEnemies.Select(enemy => enemy.NetworkId).ToArray();
        RpcId(memberId, MethodName.ReceiveRosterEnd, _expeditionId, aliveNetworkIds);
    }

    private void TrackRemotePlayer(int memberId, RemotePlayer remotePlayer)
    {
        remotePlayer.Struck += (amount, slow) => RelayStrike(memberId, amount, slow);
        if (_role != HordeRole.Host)
        {
            return;
        }

        _horde.RegisterTarget(remotePlayer);
    }

    private void RefreshRemoteTargets()
    {
        foreach (var remotePlayer in Presence.NearbyPlayers.Values)
        {
            if (_role == HordeRole.Host)
            {
                _horde.RegisterTarget(remotePlayer);
                continue;
            }

            _horde.UnregisterTarget(remotePlayer);
        }
    }

    private void RelayStrike(int memberId, float amount, float slow)
    {
        if (!IsLeading)
        {
            return;
        }

        RpcId(memberId, MethodName.ReceiveStrike, amount, slow);
    }

    private void ReportDeath(Enemy enemy, DamageHit hit)
    {
        if (!IsLeading)
        {
            return;
        }

        var killerId = hit.IsFromAlly ? _allyStrikerId : LeaderId;
        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(memberId, MethodName.ReceiveDeath, enemy.NetworkId, killerId);
        }
    }

    private void ReportShot(Enemy enemy, Vector2 direction)
    {
        if (!IsLeading)
        {
            return;
        }

        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(memberId, MethodName.ReceiveShot, enemy.NetworkId, direction);
        }
    }

    private void ReportAllyHit(Enemy enemy, DamageHit hit)
    {
        if (!IsMirroring)
        {
            return;
        }

        RpcId(
            LeaderId,
            MethodName.ReceiveAllyHit,
            enemy.NetworkId,
            hit.Amount,
            hit.IsCritical,
            hit.Direction,
            (int)hit.Element,
            hit.IsPeriodic);
    }

    private void TakeOverHorde()
    {
        _role = HordeRole.Local;
        _horde.ClaimAuthority();
    }
}
