using ArpgBase.Chat;
using Godot;

namespace ArpgBase.Online;

public sealed record RoomMessage(string Sender, string Text, string SerializedItem);

public partial class RoomChatChannel : Node
{
    private readonly Dictionary<int, ChatPace> _paceByMember = [];

    private GameRoom _room = null!;

    public event Action<RoomMessage>? MessageReceived;

    public void Initialize(GameRoom room)
    {
        _room = room;
        room.MemberLeft += memberId => _paceByMember.Remove(memberId);
    }

    public void Send(string senderName, string text, string serializedItem)
    {
        if (!_room.IsOpen)
        {
            return;
        }

        foreach (var memberId in _room.MemberNames.Keys)
        {
            RpcId(memberId, MethodName.ReceiveMessage, text, serializedItem);
        }

        MessageReceived?.Invoke(new RoomMessage(senderName, text, serializedItem));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveMessage(string text, string serializedItem)
    {
        var memberId = Multiplayer.GetRemoteSenderId();
        if (!_room.MemberNames.TryGetValue(memberId, out var memberName)
            || !FindPace(memberId).TrySend(DateTimeOffset.UtcNow)
            || ChatItemMark.Clean(text, serializedItem.Length > 0) is not { } cleanText)
        {
            return;
        }

        MessageReceived?.Invoke(new RoomMessage(memberName, cleanText, serializedItem));
    }

    private ChatPace FindPace(int memberId)
    {
        if (!_paceByMember.TryGetValue(memberId, out var pace))
        {
            pace = new ChatPace();
            _paceByMember[memberId] = pace;
        }

        return pace;
    }
}
