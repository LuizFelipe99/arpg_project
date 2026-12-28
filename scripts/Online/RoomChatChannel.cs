using ArpgBase.Chat;
using Godot;

namespace ArpgBase.Online;

public partial class RoomChatChannel : Node
{
    private readonly Dictionary<int, ChatPace> _paceByMember = [];

    private GameRoom _room = null!;

    public event Action<string, string>? MessageReceived;

    public void Initialize(GameRoom room)
    {
        _room = room;
        room.MemberLeft += memberId => _paceByMember.Remove(memberId);
    }

    public void Send(string senderName, string text)
    {
        if (!_room.IsOpen)
        {
            return;
        }

        foreach (var memberId in _room.MemberNames.Keys)
        {
            RpcId(memberId, MethodName.ReceiveMessage, text);
        }

        MessageReceived?.Invoke(senderName, text);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveMessage(string text)
    {
        var memberId = Multiplayer.GetRemoteSenderId();
        if (!_room.MemberNames.TryGetValue(memberId, out var memberName)
            || !FindPace(memberId).TrySend(DateTimeOffset.UtcNow)
            || ChatText.Clean(text) is not { } cleanText)
        {
            return;
        }

        MessageReceived?.Invoke(memberName, cleanText);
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
