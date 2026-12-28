using ArpgBase.Core;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public partial class TownPresence : Node
{
    private const int PhysicsFramesPerMotion = 3;
    private const int MotionTransferChannel = 1;

    private readonly Dictionary<int, CharacterSummary> _memberSummaries = [];
    private readonly Dictionary<int, RemotePlayer> _remotePlayers = [];

    [Export] private PackedScene _remotePlayerScene = null!;
    [Export] private Node2D _actors = null!;

    private GameRoom _room = null!;
    private Player _player = null!;
    private GameCatalog _catalog = null!;
    private CharacterSummary _ownSummary = null!;

    public event Action<int, RemotePlayer>? RemotePlayerArrived;
    public event Action<int, RemotePlayer>? RemotePlayerDeparted;
    public event Action? MemberPlacesChanged;
    public event Action? OwnPlaceChanged;

    public IReadOnlyDictionary<int, RemotePlayer> NearbyPlayers => _remotePlayers;
    public IReadOnlyDictionary<int, CharacterSummary> MemberSummaries => _memberSummaries;
    public string OwnPlaceKey => _ownSummary.PlaceKey;

    public IEnumerable<int> FindMembersAt(string placeKey)
    {
        return _memberSummaries
            .Where(entry => placeKey.Length > 0 && entry.Value.PlaceKey == placeKey)
            .Select(entry => entry.Key);
    }

    public void Initialize(GameRoom room, Player player, GameCatalog catalog)
    {
        _room = room;
        _player = player;
        _catalog = catalog;
        _ownSummary = new CharacterSummary(player.Character.Look, string.Empty);
        player.Character.Changed += () => UpdateOwnSummary(_ownSummary with { Look = player.Character.Look });
        room.MemberJoined += SendSummary;
        room.MemberLeft += ForgetMember;
        room.Closing += ForgetEveryone;
    }

    public void EnterPlace(string placeKey)
    {
        UpdateOwnSummary(_ownSummary with { PlaceKey = placeKey });
        foreach (var memberId in _memberSummaries.Keys)
        {
            RefreshRemotePlayer(memberId);
        }

        OwnPlaceChanged?.Invoke();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_remotePlayers.Count == 0 || Engine.GetPhysicsFrames() % PhysicsFramesPerMotion != 0)
        {
            return;
        }

        var motion = _player.Motion;
        var sentSeconds = Time.GetTicksMsec() / 1000d;
        foreach (var memberId in _remotePlayers.Keys)
        {
            RpcId(
                memberId,
                MethodName.ReceiveMotion,
                sentSeconds,
                motion.Position,
                motion.AimAngle,
                motion.LiftRatio,
                motion.IsDashing,
                motion.AttackCount,
                _player.Vitals.HealthRatio);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveSummary(int level, string classId, string skinId, string weaponId, string shieldId, string auraId, string titleId, string placeKey)
    {
        var memberId = Multiplayer.GetRemoteSenderId();
        if (!_room.MemberNames.ContainsKey(memberId))
        {
            return;
        }

        var characterClass = _catalog.GetClassOrDefault(classId);
        var look = new PlayerLook(
            characterClass,
            Math.Clamp(level, 1, Character.MaximumLevel),
            _catalog.GetSkinOrDefault(skinId, characterClass),
            _catalog.FindWeapon(weaponId, characterClass),
            _catalog.FindShield(shieldId),
            _catalog.GetAuraOrDefault(auraId),
            _catalog.GetTitleOrDefault(titleId));
        _memberSummaries[memberId] = new CharacterSummary(look, placeKey);
        RefreshRemotePlayer(memberId);
        MemberPlacesChanged?.Invoke();
    }

    [Rpc(
        MultiplayerApi.RpcMode.AnyPeer,
        TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered,
        TransferChannel = MotionTransferChannel)]
    private void ReceiveMotion(
        double sentSeconds,
        Vector2 position,
        float aimAngle,
        float liftRatio,
        bool isDashing,
        int attackCount,
        float healthRatio)
    {
        var isValid = double.IsFinite(sentSeconds) && position.IsFinite()
            && float.IsFinite(aimAngle) && float.IsFinite(liftRatio) && float.IsFinite(healthRatio);
        if (!isValid || !_remotePlayers.TryGetValue(Multiplayer.GetRemoteSenderId(), out var remotePlayer))
        {
            return;
        }

        remotePlayer.Follow(
            sentSeconds,
            new PlayerMotion(position, aimAngle, Mathf.Clamp(liftRatio, 0f, 1f), isDashing, attackCount));
        remotePlayer.ShowHealth(Mathf.Clamp(healthRatio, 0f, 1f));
    }

    private void UpdateOwnSummary(CharacterSummary summary)
    {
        if (summary == _ownSummary)
        {
            return;
        }

        _ownSummary = summary;
        foreach (var memberId in _room.MemberNames.Keys)
        {
            SendSummary(memberId);
        }
    }

    private void SendSummary(int memberId)
    {
        var look = _ownSummary.Look;
        RpcId(
            memberId,
            MethodName.ReceiveSummary,
            look.Level,
            look.Class.Id,
            look.Skin.Id,
            look.Weapon?.Id ?? string.Empty,
            look.Shield?.Id ?? string.Empty,
            look.Aura.Id,
            look.Title.Id,
            _ownSummary.PlaceKey);
    }

    private void RefreshRemotePlayer(int memberId)
    {
        var summary = _memberSummaries[memberId];
        if (!summary.IsInSamePlaceAs(_ownSummary))
        {
            RemoveRemotePlayer(memberId);
            return;
        }

        if (_remotePlayers.TryGetValue(memberId, out var remotePlayer))
        {
            remotePlayer.Wear(summary.Look);
            return;
        }

        var arrivedPlayer = CreateRemotePlayer(_room.MemberNames[memberId], summary.Look);
        _remotePlayers[memberId] = arrivedPlayer;
        RemotePlayerArrived?.Invoke(memberId, arrivedPlayer);
    }

    private RemotePlayer CreateRemotePlayer(string memberName, PlayerLook look)
    {
        var remotePlayer = _remotePlayerScene.Instantiate<RemotePlayer>();
        remotePlayer.Initialize(memberName, look, _catalog);
        _actors.AddChild(remotePlayer);
        return remotePlayer;
    }

    private void RemoveRemotePlayer(int memberId)
    {
        if (!_remotePlayers.Remove(memberId, out var remotePlayer))
        {
            return;
        }

        RemotePlayerDeparted?.Invoke(memberId, remotePlayer);
        remotePlayer.QueueFree();
    }

    private void ForgetMember(int memberId)
    {
        _memberSummaries.Remove(memberId);
        RemoveRemotePlayer(memberId);
        MemberPlacesChanged?.Invoke();
    }

    private void ForgetEveryone()
    {
        foreach (var memberId in _memberSummaries.Keys.ToList())
        {
            ForgetMember(memberId);
        }
    }
}
