using ArpgBase.Rifts;
using Godot;

namespace ArpgBase.Online;

public partial class RiftChannel : Node
{
    private const int LeaderId = 1;

    private GameRoom _room = null!;

    public event Action<RiftSnapshot>? SnapshotReceived;
    public event Action<int>? DeathReported;

    private int SenderId => Multiplayer.GetRemoteSenderId();

    public void Initialize(GameRoom room)
    {
        _room = room;
    }

    public void Broadcast(RiftSnapshot snapshot)
    {
        if (!_room.IsHost)
        {
            return;
        }

        foreach (var memberId in _room.MemberNames.Keys)
        {
            RpcId(
                memberId,
                MethodName.ReceiveSnapshot,
                snapshot.Seed,
                snapshot.Progress,
                snapshot.ElapsedSeconds,
                snapshot.IsGuardianAwake);
        }
    }

    public void ReportDeath(int seed)
    {
        if (!_room.IsGuest)
        {
            return;
        }

        RpcId(LeaderId, MethodName.ReceiveDeath, seed);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveSnapshot(int seed, float progress, float elapsedSeconds, bool isGuardianAwake)
    {
        if (SenderId != LeaderId || !float.IsFinite(progress) || !float.IsFinite(elapsedSeconds))
        {
            return;
        }

        SnapshotReceived?.Invoke(new RiftSnapshot(seed, progress, elapsedSeconds, isGuardianAwake));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveDeath(int seed)
    {
        if (!_room.IsHost || !_room.MemberNames.ContainsKey(SenderId))
        {
            return;
        }

        DeathReported?.Invoke(seed);
    }
}
