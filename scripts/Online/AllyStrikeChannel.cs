using ArpgBase.Combat;
using ArpgBase.Enemies;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public partial class AllyStrikeChannel : Node
{
    private const int HitsPerPacket = 60;

    private readonly List<AllyHit> _pendingHits = [];

    private GameRoom _room = null!;
    private EnemyHorde _horde = null!;
    private Player _player = null!;

    public int StrikerId { get; private set; }

    private int SenderId => Multiplayer.GetRemoteSenderId();

    public void Initialize(GameRoom room, EnemyHorde horde, Player player)
    {
        _room = room;
        _horde = horde;
        _player = player;
        horde.EnemyHitReported += RememberHit;
        horde.EnemyStatusReported += ReportStatus;
        horde.EnemyDragReported += ReportDrag;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_pendingHits.Count == 0)
        {
            return;
        }

        if (_room.Horde.IsMirroring)
        {
            foreach (var hits in _pendingHits.Chunk(HitsPerPacket))
            {
                Send(hits);
            }
        }

        _pendingHits.Clear();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveHits(int[] networkIds, float[] amounts, Vector2[] directions, int[] traits)
    {
        var count = networkIds.Length;
        if (count > HitsPerPacket || amounts.Length != count || directions.Length != count || traits.Length != count)
        {
            return;
        }

        for (var index = 0; index < count; index++)
        {
            Strike(AllyHit.Read(networkIds[index], amounts[index], directions[index], traits[index]));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveStatus(int networkId, int kind, float value)
    {
        var isValid = float.IsFinite(value) && value >= 0f && Enum.IsDefined((StatusKind)kind);
        if (!isValid || FindStruckEnemy(networkId) is not { } enemy)
        {
            return;
        }

        enemy.ApplyAllyStatus(new StatusApplication((StatusKind)kind, value), _player);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveDrag(int networkId, Vector2 destination, float speed)
    {
        var isValid = destination.IsFinite() && float.IsFinite(speed) && speed >= 0f;
        if (!isValid || FindStruckEnemy(networkId) is not { } enemy)
        {
            return;
        }

        enemy.Drag(destination, speed);
    }

    private void Strike(AllyHit hit)
    {
        if (!hit.IsValid || FindStruckEnemy(hit.NetworkId) is not { } enemy)
        {
            return;
        }

        StrikerId = SenderId;
        enemy.TakeDamage(new DamageHit(
            hit.Amount, hit.IsCritical, hit.Direction, _player, hit.Element, hit.IsPeriodic, IsFromAlly: true));
        StrikerId = 0;
    }

    private Enemy? FindStruckEnemy(int networkId)
    {
        if (!_room.Horde.IsLeading || !_room.Presence.NearbyPlayers.ContainsKey(SenderId))
        {
            return null;
        }

        return _horde.FindByNetworkId(networkId) is { IsAlive: true } enemy ? enemy : null;
    }

    private void RememberHit(Enemy enemy, DamageHit hit)
    {
        if (!_room.Horde.IsMirroring)
        {
            return;
        }

        _pendingHits.Add(new AllyHit(
            enemy.NetworkId, hit.Amount, hit.Direction, hit.Element, hit.IsCritical, hit.IsPeriodic));
    }

    private void Send(AllyHit[] hits)
    {
        RpcId(
            _room.Horde.AuthorityId,
            MethodName.ReceiveHits,
            Array.ConvertAll(hits, hit => hit.NetworkId),
            Array.ConvertAll(hits, hit => hit.Amount),
            Array.ConvertAll(hits, hit => hit.Direction),
            Array.ConvertAll(hits, hit => hit.Traits));
    }

    private void ReportStatus(Enemy enemy, StatusApplication application)
    {
        if (!_room.Horde.IsMirroring)
        {
            return;
        }

        RpcId(
            _room.Horde.AuthorityId,
            MethodName.ReceiveStatus,
            enemy.NetworkId,
            (int)application.Kind,
            application.Value);
    }

    private void ReportDrag(Enemy enemy, Vector2 destination, float speed)
    {
        if (!_room.Horde.IsMirroring)
        {
            return;
        }

        RpcId(_room.Horde.AuthorityId, MethodName.ReceiveDrag, enemy.NetworkId, destination, speed);
    }
}
