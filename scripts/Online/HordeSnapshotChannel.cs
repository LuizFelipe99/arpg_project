using ArpgBase.Combat;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Online;

public partial class HordeSnapshotChannel : Node
{
    private const int PhysicsFramesPerSnapshot = 3;
    private const int SnapshotTransferChannel = 2;
    private const int EnemiesPerPacket = 40;

    private readonly HordeSnapshotFilter _filter = new();
    private readonly List<Enemy> _awakeEnemies = [];

    private GameRoom _room = null!;
    private EnemyHorde _horde = null!;

    private TownPresence Presence => _room.Presence;

    public void Initialize(GameRoom room, EnemyHorde horde)
    {
        _room = room;
        _horde = horde;
        Presence.RemotePlayerArrived += (memberId, _) => _filter.Forget(memberId);
        Presence.RemotePlayerDeparted += (memberId, _) => _filter.Forget(memberId);
    }

    public override void _PhysicsProcess(double delta)
    {
        var isSnapshotFrame = Engine.GetPhysicsFrames() % PhysicsFramesPerSnapshot == 0;
        if (!isSnapshotFrame || !_room.Horde.IsLeading || Presence.NearbyPlayers.Count == 0)
        {
            return;
        }

        _awakeEnemies.Clear();
        _awakeEnemies.AddRange(_horde.Enemies.Where(enemy => enemy.IsAwake && enemy.IsAlive));
        _filter.BeginSnapshot();
        foreach (var (memberId, remotePlayer) in Presence.NearbyPlayers)
        {
            var enemies = _filter.SelectFor(memberId, remotePlayer.GlobalPosition, _awakeEnemies);
            foreach (var packet in enemies.Chunk(EnemiesPerPacket))
            {
                Send(memberId, packet);
            }
        }
    }

    private void Send(int memberId, Enemy[] enemies)
    {
        RpcId(
            memberId,
            MethodName.ReceiveSnapshot,
            Array.ConvertAll(enemies, enemy => enemy.NetworkId),
            Array.ConvertAll(enemies, enemy => enemy.GlobalPosition),
            Array.ConvertAll(enemies, enemy => enemy.Health),
            Array.ConvertAll(enemies, enemy => enemy.AttackCount),
            Array.ConvertAll(enemies, enemy => (int)enemy.Status.Mask));
    }

    [Rpc(
        MultiplayerApi.RpcMode.AnyPeer,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered,
        TransferChannel = SnapshotTransferChannel)]
    private void ReceiveSnapshot(
        int[] networkIds, Vector2[] positions, float[] healths, int[] attackCounts, int[] statusMasks)
    {
        var count = networkIds.Length;
        var hasMatchingLengths = positions.Length == count && healths.Length == count
            && attackCounts.Length == count && statusMasks.Length == count;
        if (!_room.Horde.IsMirroring || !_room.Horde.IsFromAuthority(Multiplayer.GetRemoteSenderId()) || !hasMatchingLengths)
        {
            return;
        }

        for (var index = 0; index < count; index++)
        {
            var isValid = positions[index].IsFinite() && float.IsFinite(healths[index]);
            if (!isValid || _horde.FindByNetworkId(networkIds[index]) is not { IsReplica: true } replica)
            {
                continue;
            }

            replica.Mirror(new EnemyReplicaState(
                positions[index], healths[index], attackCounts[index], (StatusMask)statusMasks[index]));
        }
    }
}
