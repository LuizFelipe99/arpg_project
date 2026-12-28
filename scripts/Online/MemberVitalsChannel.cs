using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public partial class MemberVitalsChannel : Node
{
    private const int PhysicsFramesPerReport = 6;
    private const int VitalsTransferChannel = 1;

    private readonly Dictionary<int, MemberVitals> _vitalsByMember = [];

    private GameRoom _room = null!;
    private Player? _player;

    public void Initialize(GameRoom room, Player player)
    {
        _room = room;
        _player = player;
        room.MemberLeft += memberId => _vitalsByMember.Remove(memberId);
        room.Closing += _vitalsByMember.Clear;
    }

    public MemberVitals? Find(int memberId)
    {
        return _vitalsByMember.TryGetValue(memberId, out var vitals) ? vitals : null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_player is null || !_room.IsOpen || Engine.GetPhysicsFrames() % PhysicsFramesPerReport != 0)
        {
            return;
        }

        var vitals = _player.Vitals;
        var stats = _player.Character.Stats;
        foreach (var memberId in _room.MemberNames.Keys)
        {
            RpcId(
                memberId,
                MethodName.ReceiveVitals,
                vitals.Health,
                stats.MaximumHealth,
                vitals.Mana,
                stats.MaximumMana);
        }
    }

    [Rpc(
        MultiplayerApi.RpcMode.AnyPeer,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered,
        TransferChannel = VitalsTransferChannel)]
    private void ReceiveVitals(float health, float maximumHealth, float mana, float maximumMana)
    {
        var memberId = Multiplayer.GetRemoteSenderId();
        var vitals = new MemberVitals(health, maximumHealth, mana, maximumMana);
        if (!vitals.IsValid || !_room.MemberNames.ContainsKey(memberId))
        {
            return;
        }

        _vitalsByMember[memberId] = vitals;
    }
}
