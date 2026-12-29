using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Online;

public partial class HordeChannel : Node
{
    private GameRoom _room = null!;
    private EnemyHorde _horde = null!;
    private ZoneNavigator _navigator = null!;
    private GameCatalog _catalog = null!;
    private Player _player = null!;
    private DifficultyDefinition _difficulty = null!;
    private HordeRole _role = HordeRole.Local;
    private HordeAuthority _authority = HordeAuthority.None;
    private int _expeditionId;
    private int _rosterSourceId;
    private bool _isAwaitingRoster;
    private bool _hasRoster;

    private TownPresence Presence => _room.Presence;
    private int SenderId => Multiplayer.GetRemoteSenderId();
    private int OwnId => Multiplayer.GetUniqueId();
    private bool IsInSharedMap => _role == HordeRole.Shared && _room.IsOpen;
    private bool IsAuthorityKnown => _authority.ExpeditionId == _expeditionId && _authority.AuthorityId != 0;
    public bool IsLeading => IsInSharedMap && _authority.AuthorityId == OwnId && !_isAwaitingRoster;
    public bool IsMirroring => IsInSharedMap && IsAuthorityKnown && _authority.AuthorityId != OwnId;
    public int AuthorityId => _authority.AuthorityId;
    private bool IsFromRosterSource => SenderId == _rosterSourceId || IsFromAuthority(SenderId);

    public void Initialize(GameRoom room, EnemyHorde horde, ZoneNavigator navigator, GameCatalog catalog, Player player)
    {
        _room = room;
        _horde = horde;
        _navigator = navigator;
        _catalog = catalog;
        _player = player;
        _difficulty = catalog.Difficulties[0];
        Presence.RemotePlayerArrived += TrackRemotePlayer;
        Presence.RemotePlayerDeparted += (_, remotePlayer) => horde.UnregisterTarget(remotePlayer);
        Presence.MemberPlacesChanged += ElectAuthority;
        Presence.MemberPlacesChanged += ScaleHealthForGroup;
        Presence.RemotePlayerArrived += (_, _) => ScaleHealthForGroup();
        Presence.RemotePlayerDeparted += (_, _) => ScaleHealthForGroup();
        room.MemberJoined += AnnounceAuthorityTo;
        room.Closing += TakeOverHorde;
        horde.EnemyDied += ReportDeath;
        horde.EnemyShot += ReportShot;
        horde.MinionSummoned += ReportMinion;
    }

    public bool IsFromAuthority(int senderId) => IsAuthorityKnown && senderId == _authority.AuthorityId;

    public void EnterZone(HordeRole role, int expeditionId, DifficultyDefinition difficulty)
    {
        _role = role;
        _difficulty = difficulty;
        _isAwaitingRoster = false;
        _rosterSourceId = 0;
        if (role == HordeRole.Local)
        {
            _horde.ClaimAuthority();
            RefreshRemoteTargets();
            ElectAuthority();
            ScaleHealthForGroup();
            return;
        }

        _expeditionId = expeditionId;
        _hasRoster = _room.IsHost;
        if (!_room.IsHost)
        {
            _horde.MirrorAuthority();
            RequestRoster();
        }

        RefreshRemoteTargets();
        ElectAuthority();
        ScaleHealthForGroup();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveAuthority(int expeditionId, int authorityId, int previousId, bool isPreviousLive)
    {
        if (SenderId != HordeAuthority.Leader)
        {
            return;
        }

        Adopt(new HordeAuthority(expeditionId, authorityId, previousId, isPreviousLive));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveRosterRequest(int expeditionId)
    {
        if (!_room.MemberNames.ContainsKey(SenderId) || expeditionId != _expeditionId)
        {
            return;
        }

        if (IsLeading)
        {
            SendRoster(SenderId, _horde.Enemies);
            return;
        }

        if (!_room.IsHost || IsInSharedMap)
        {
            return;
        }

        SendRoster(SenderId, _navigator.SuspendedEnemies);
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
        if (!IsAcceptingRoster(expeditionId) || !isValid)
        {
            return;
        }

        var replica = _horde.FindByNetworkId(networkId)
            ?? AdoptLocalBoss(networkId, definitionId)
            ?? CreateReplica(networkId, definitionId, level, isElite, position);
        if (replica is null)
        {
            return;
        }

        replica.SettleMirroredAttacks(attackCount);
        replica.Mirror(new EnemyReplicaState(position, health, attackCount, StatusMask.None));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveRosterEnd(int expeditionId, int[] aliveNetworkIds)
    {
        if (!IsAcceptingRoster(expeditionId))
        {
            return;
        }

        var aliveIds = aliveNetworkIds.ToHashSet();
        foreach (var enemy in _horde.Enemies.Where(enemy => !aliveIds.Contains(enemy.NetworkId)).ToList())
        {
            _horde.Dismiss(enemy);
        }

        _hasRoster = true;
        if (!_isAwaitingRoster)
        {
            return;
        }

        Claim();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveDeath(int expeditionId, int networkId, int killerId)
    {
        var isFromCurrentAuthority = SenderId == _authority.AuthorityId && expeditionId == _authority.ExpeditionId;
        if (!isFromCurrentAuthority || expeditionId != _expeditionId)
        {
            return;
        }

        if (!IsInSharedMap)
        {
            ForgetSuspendedEnemy(networkId);
            return;
        }

        if (_horde.FindByNetworkId(networkId) is not { IsReplica: true } replica)
        {
            return;
        }

        var isOwnKill = killerId == OwnId;
        replica.Collapse(new DamageHit(0f, false, Vector2.Zero, _player, Element.Physical, IsFromAlly: !isOwnKill));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveStrike(float amount, int element, float slow)
    {
        var isValid = float.IsFinite(amount) && amount >= 0f && float.IsFinite(slow) && Enum.IsDefined((Element)element);
        if (!IsMirroring || !IsFromAuthority(SenderId) || !isValid)
        {
            return;
        }

        _player.TakeDamage(amount, (Element)element, Mathf.Clamp(slow, 0f, 1f));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveShot(int networkId, Vector2 direction)
    {
        var isValid = direction.IsFinite() && !direction.IsZeroApprox();
        if (!IsMirroring || !IsFromAuthority(SenderId) || !isValid)
        {
            return;
        }

        if (_horde.FindByNetworkId(networkId) is not { IsReplica: true } replica)
        {
            return;
        }

        _horde.ReplayShot(replica, direction.Normalized());
    }

    private void ElectAuthority()
    {
        if (!_room.IsHost || _room.Expedition.Current is not { } expedition)
        {
            return;
        }

        var membersInMap = Presence.FindMembersAt(Expedition.DescribePlace(expedition.Id)).ToList();
        var isLeaderInMap = IsInSharedMap && _expeditionId == expedition.Id;
        var currentId = _authority.ExpeditionId == expedition.Id ? _authority.AuthorityId : 0;
        var electedId = HordeAuthority.Elect(isLeaderInMap, currentId, membersInMap);
        if (electedId != currentId || _authority.ExpeditionId != expedition.Id)
        {
            var isPreviousLive = IsPresentInMap(currentId, isLeaderInMap, membersInMap);
            Proclaim(new HordeAuthority(expedition.Id, electedId, currentId, isPreviousLive));
            return;
        }

        var hasLostPrevious = _authority.IsPreviousLive
            && !IsPresentInMap(_authority.PreviousId, isLeaderInMap, membersInMap);
        if (!hasLostPrevious)
        {
            return;
        }

        Proclaim(_authority with { IsPreviousLive = false });
    }

    private static bool IsPresentInMap(int peerId, bool isLeaderInMap, IReadOnlyCollection<int> membersInMap)
    {
        return peerId == HordeAuthority.Leader ? isLeaderInMap : membersInMap.Contains(peerId);
    }

    private void Proclaim(HordeAuthority authority)
    {
        foreach (var memberId in _room.MemberNames.Keys)
        {
            SendAuthority(memberId, authority);
        }

        Adopt(authority);
    }

    private void AnnounceAuthorityTo(int memberId)
    {
        if (!_room.IsHost || _authority.AuthorityId == 0)
        {
            return;
        }

        SendAuthority(memberId, _authority with { IsPreviousLive = false });
    }

    private void SendAuthority(int memberId, HordeAuthority authority)
    {
        RpcId(
            memberId,
            MethodName.ReceiveAuthority,
            authority.ExpeditionId,
            authority.AuthorityId,
            authority.PreviousId,
            authority.IsPreviousLive);
    }

    private void Adopt(HordeAuthority authority)
    {
        _authority = authority;
        if (!IsInSharedMap || authority.ExpeditionId != _expeditionId)
        {
            return;
        }

        if (authority.AuthorityId == OwnId)
        {
            TakeAuthority(authority);
            return;
        }

        YieldAuthority(authority);
    }

    private void TakeAuthority(HordeAuthority authority)
    {
        var isPreviousHoldingState = authority.IsPreviousLive && authority.PreviousId is not 0
            && authority.PreviousId != OwnId;
        if (!isPreviousHoldingState && _hasRoster)
        {
            Claim();
            return;
        }

        _isAwaitingRoster = true;
        _rosterSourceId = isPreviousHoldingState ? authority.PreviousId : HordeAuthority.Leader;
        _horde.MirrorAuthority();
        RefreshRemoteTargets();
        if (isPreviousHoldingState)
        {
            return;
        }

        RpcId(HordeAuthority.Leader, MethodName.ReceiveRosterRequest, _expeditionId);
    }

    private void YieldAuthority(HordeAuthority authority)
    {
        var isHandingOver = authority.PreviousId == OwnId && authority.IsPreviousLive && authority.AuthorityId != 0;
        if (isHandingOver)
        {
            SendRoster(authority.AuthorityId, _horde.Enemies);
        }

        _isAwaitingRoster = false;
        _horde.MirrorAuthority();
        RefreshRemoteTargets();
    }

    private void Claim()
    {
        _isAwaitingRoster = false;
        _hasRoster = true;
        _horde.ClaimAuthority();
        RefreshRemoteTargets();
        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            SendRoster(memberId, _horde.Enemies);
        }
    }

    private void RequestRoster()
    {
        _rosterSourceId = IsAuthorityKnown && _authority.AuthorityId != OwnId
            ? _authority.AuthorityId
            : HordeAuthority.Leader;
        RpcId(_rosterSourceId, MethodName.ReceiveRosterRequest, _expeditionId);
    }

    private bool IsAcceptingRoster(int expeditionId)
    {
        return IsInSharedMap && expeditionId == _expeditionId && _horde.IsMirroringAuthority && IsFromRosterSource;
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

    private void ForgetSuspendedEnemy(int networkId)
    {
        if (_navigator.SuspendedEnemies.FirstOrDefault(enemy => enemy.NetworkId == networkId) is not { } enemy)
        {
            return;
        }

        _navigator.DismissSuspendedEnemy(enemy);
    }

    private Enemy? AdoptLocalBoss(int networkId, string definitionId)
    {
        if (_horde.Boss is not { IsReplica: true } boss || boss.Definition.Id != definitionId)
        {
            return null;
        }

        boss.NetworkId = networkId;
        return boss;
    }

    private void ReportMinion(Enemy minion)
    {
        if (!IsLeading)
        {
            return;
        }

        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            SendReplica(memberId, minion);
        }
    }

    private void SendRoster(int memberId, IEnumerable<Enemy> enemies)
    {
        var aliveEnemies = enemies.Where(enemy => enemy.IsAlive).ToList();
        foreach (var enemy in aliveEnemies)
        {
            SendReplica(memberId, enemy);
        }

        var aliveNetworkIds = aliveEnemies.Select(enemy => enemy.NetworkId).ToArray();
        RpcId(memberId, MethodName.ReceiveRosterEnd, _expeditionId, aliveNetworkIds);
    }

    private void SendReplica(int memberId, Enemy enemy)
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

    private void TrackRemotePlayer(int memberId, RemotePlayer remotePlayer)
    {
        remotePlayer.Struck += (amount, element, slow) => RelayStrike(memberId, amount, element, slow);
        if (!IsLeading)
        {
            return;
        }

        _horde.RegisterTarget(remotePlayer);
    }

    private void RefreshRemoteTargets()
    {
        foreach (var remotePlayer in Presence.NearbyPlayers.Values)
        {
            if (IsLeading)
            {
                _horde.RegisterTarget(remotePlayer);
                continue;
            }

            _horde.UnregisterTarget(remotePlayer);
        }
    }

    private void RelayStrike(int memberId, float amount, Element element, float slow)
    {
        if (!IsLeading)
        {
            return;
        }

        RpcId(memberId, MethodName.ReceiveStrike, amount, (int)element, slow);
    }

    private void ReportDeath(Enemy enemy, DamageHit hit)
    {
        if (!IsLeading)
        {
            return;
        }

        var killerId = hit.IsFromAlly ? _room.AllyStrikes.StrikerId : OwnId;
        foreach (var memberId in _room.MemberNames.Keys)
        {
            RpcId(memberId, MethodName.ReceiveDeath, _expeditionId, enemy.NetworkId, killerId);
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

    private void ScaleHealthForGroup()
    {
        var playerCount = IsInSharedMap ? 1 + Presence.NearbyPlayers.Count : 1;
        _horde.ScaleHealthForGroup(_catalog.Group.CalculateHealthMultiplier(playerCount));
    }

    private void TakeOverHorde()
    {
        _authority = HordeAuthority.None;
        _isAwaitingRoster = false;
        _horde.ClaimAuthority();
    }
}
