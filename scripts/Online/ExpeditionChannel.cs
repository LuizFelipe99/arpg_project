using ArpgBase.Rifts;
using Godot;

namespace ArpgBase.Online;

public partial class ExpeditionChannel : Node
{
    private const int LeaderId = 1;

    private GameRoom _room = null!;
    private Func<Vector2> _locateLeader = null!;
    private int _lastExpeditionId;

    public event Action<Expedition, int, Vector2>? Started;
    public event Action<Expedition, Vector2>? JoinApproved;
    public event Action? Abandoned;

    public Expedition? Current { get; private set; }
    public int? JoinedId { get; private set; }
    public int? ActiveId => _room.IsGuest ? JoinedId : Current?.Id;
    public string LeaderName => _room.MemberNames.GetValueOrDefault(LeaderId, Localize("O grupo"));
    public bool CanJoin => _room.IsGuest && Current is not null && JoinedId != Current.Id;

    private int SenderId => Multiplayer.GetRemoteSenderId();

    public void Initialize(GameRoom room, Func<Vector2> locateLeader)
    {
        _room = room;
        _locateLeader = locateLeader;
        room.MemberJoined += memberId => SendCurrent(memberId);
        room.Closing += ForgetLeader;
    }

    public void Begin(string zoneId, string difficultyId, int seed, Vector2 leaderPosition, RiftTicket? rift)
    {
        var previousId = Current?.Id ?? 0;
        Current = new Expedition(
            ++_lastExpeditionId,
            zoneId,
            difficultyId,
            seed,
            rift?.Level ?? 0,
            rift?.Act ?? 0,
            rift?.Mode ?? RiftFightMode.Normal);
        if (!_room.IsHost)
        {
            return;
        }

        foreach (var memberId in _room.MemberNames.Keys)
        {
            SendStart(memberId, previousId, leaderPosition);
        }
    }

    public void End()
    {
        if (Current is not { } expedition)
        {
            return;
        }

        Current = null;
        if (!_room.IsHost)
        {
            return;
        }

        foreach (var memberId in _room.MemberNames.Keys)
        {
            RpcId(memberId, MethodName.ReceiveEnd, expedition.Id);
        }
    }

    public void RequestJoin()
    {
        if (!CanJoin)
        {
            return;
        }

        RpcId(LeaderId, MethodName.ReceiveJoinRequest);
    }

    public void MarkJoined(int expeditionId)
    {
        JoinedId = expeditionId;
        _room.Refresh();
    }

    public void Leave()
    {
        JoinedId = null;
        _room.Refresh();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveStart(
        int expeditionId,
        string zoneId,
        string difficultyId,
        int seed,
        int riftLevel,
        int riftAct,
        int riftMode,
        int previousId,
        Vector2 leaderPosition)
    {
        if (SenderId != LeaderId || !leaderPosition.IsFinite() || riftLevel < 0 || !Enum.IsDefined((RiftFightMode)riftMode))
        {
            return;
        }

        Current = new Expedition(expeditionId, zoneId, difficultyId, seed, riftLevel, riftAct, (RiftFightMode)riftMode);
        Started?.Invoke(Current, previousId, leaderPosition);
        _room.Refresh();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveEnd(int expeditionId)
    {
        if (SenderId != LeaderId || Current?.Id != expeditionId)
        {
            return;
        }

        Current = null;
        Abandoned?.Invoke();
        _room.Refresh();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveJoinRequest()
    {
        if (!_room.IsHost || Current is not { } expedition)
        {
            RpcId(SenderId, MethodName.ReceiveJoinRefusal);
            return;
        }

        RpcId(SenderId, MethodName.ReceiveJoinApproval, expedition.Id, _locateLeader());
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveJoinApproval(int expeditionId, Vector2 leaderPosition)
    {
        var isCurrent = SenderId == LeaderId && Current?.Id == expeditionId;
        if (!isCurrent || !leaderPosition.IsFinite())
        {
            return;
        }

        JoinApproved?.Invoke(Current!, leaderPosition);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveJoinRefusal()
    {
        if (SenderId != LeaderId)
        {
            return;
        }

        _room.Notify(Localize("O grupo não está em um mapa agora."));
    }

    private void SendCurrent(int memberId)
    {
        if (!_room.IsHost || Current is null)
        {
            return;
        }

        SendStart(memberId, 0, _locateLeader());
    }

    private void SendStart(int memberId, int previousId, Vector2 leaderPosition)
    {
        var expedition = Current!;
        RpcId(
            memberId,
            MethodName.ReceiveStart,
            expedition.Id,
            expedition.ZoneId,
            expedition.DifficultyId,
            expedition.Seed,
            expedition.RiftLevel,
            expedition.RiftAct,
            (int)expedition.RiftMode,
            previousId,
            leaderPosition);
    }

    private void ForgetLeader()
    {
        if (_room.IsHost)
        {
            return;
        }

        Current = null;
        JoinedId = null;
    }
}
