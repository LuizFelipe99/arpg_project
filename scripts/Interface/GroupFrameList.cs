using ArpgBase.Online;
using Godot;

namespace ArpgBase.Interface;

public partial class GroupFrameList : VBoxContainer
{
    private const int FrameSpacing = 10;

    private readonly Dictionary<int, GroupMemberFrame> _framesByMember = [];

    private GameRoom? _room;
    private PlayerFrameLayout _layout = null!;

    public void Initialize(GameRoom room, PlayerFrameLayout layout)
    {
        _room = room;
        _layout = layout;
        MouseFilter = MouseFilterEnum.Ignore;
        Position = new Vector2(layout.MarginLeft, layout.MarginTop);
        AddThemeConstantOverride("separation", FrameSpacing);
        room.MemberLeft += RemoveFrame;
        room.Closing += RemoveEveryFrame;
    }

    public override void _Process(double delta)
    {
        if (_room is null)
        {
            return;
        }

        foreach (var (memberId, summary) in _room.Presence.MemberSummaries)
        {
            var frame = FindOrCreateFrame(memberId);
            frame.Display(
                summary.Look, _room.Vitals.Find(memberId), _room.Presence.NearbyPlayers.ContainsKey(memberId));
        }
    }

    private GroupMemberFrame FindOrCreateFrame(int memberId)
    {
        if (_framesByMember.TryGetValue(memberId, out var existingFrame))
        {
            return existingFrame;
        }

        var frame = new GroupMemberFrame();
        frame.Initialize(_room!.MemberNames[memberId], _layout);
        AddChild(frame);
        _framesByMember[memberId] = frame;
        return frame;
    }

    private void RemoveFrame(int memberId)
    {
        if (_framesByMember.Remove(memberId, out var frame))
        {
            frame.QueueFree();
        }
    }

    private void RemoveEveryFrame()
    {
        foreach (var memberId in _framesByMember.Keys.ToList())
        {
            RemoveFrame(memberId);
        }
    }
}
