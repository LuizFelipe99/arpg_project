using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public partial class CombatEchoChannel : Node
{
    private const double LoadoutIntervalSeconds = 0.5d;

    private readonly Dictionary<int, CharacterSave> _loadouts = [];
    private readonly Dictionary<int, Player> _echoes = [];
    private readonly MinionChannel _minionChannel = new() { Name = nameof(MinionChannel) };

    [Export] private PackedScene _playerScene = null!;
    [Export] private Node2D _actors = null!;

    private GameRoom _room = null!;
    private Player _player = null!;
    private GameCatalog _catalog = null!;
    private CombatDirector _combatDirector = null!;
    private LoadoutSerializer _loadoutSerializer = null!;
    private string _sharedLoadout = string.Empty;
    private bool _isLoadoutOutdated = true;
    private double _loadoutCountdown;

    private TownPresence Presence => _room.Presence;
    private int SenderId => Multiplayer.GetRemoteSenderId();

    public void Initialize(GameRoom room, Player player, GameCatalog catalog, CombatDirector combatDirector)
    {
        _room = room;
        _player = player;
        _catalog = catalog;
        _combatDirector = combatDirector;
        _loadoutSerializer = new LoadoutSerializer(catalog);
        _minionChannel.Initialize(room, player, catalog, combatDirector, memberId => _echoes.GetValueOrDefault(memberId));
        AddChild(_minionChannel);
        player.ShotRequested += ShareShot;
        player.SkillCast += ShareCast;
        player.Character.Changed += () => _isLoadoutOutdated = true;
        room.MemberJoined += GreetMember;
        room.MemberLeft += ForgetMember;
        room.Closing += ForgetEveryone;
        Presence.RemotePlayerArrived += (memberId, _) => RefreshEcho(memberId);
        Presence.RemotePlayerDeparted += (memberId, _) => RemoveEcho(memberId);
    }

    public override void _PhysicsProcess(double delta)
    {
        ShareLoadoutInTime(delta);
        foreach (var (memberId, echo) in _echoes)
        {
            if (!Presence.NearbyPlayers.TryGetValue(memberId, out var remotePlayer))
            {
                continue;
            }

            echo.Shadow(remotePlayer.GlobalPosition);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveLoadout(string serializedLoadout)
    {
        if (!_room.MemberNames.ContainsKey(SenderId))
        {
            return;
        }

        if (_loadoutSerializer.Deserialize(serializedLoadout) is not { } loadout)
        {
            return;
        }

        _loadouts[SenderId] = loadout;
        if (_echoes.TryGetValue(SenderId, out var echo))
        {
            echo.AdoptEchoCharacter(new Character(loadout, _catalog));
            return;
        }

        RefreshEcho(SenderId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveShot(Vector2 origin, Vector2 direction)
    {
        var isValid = origin.IsFinite() && direction.IsFinite() && !direction.IsZeroApprox();
        if (!isValid || !_echoes.TryGetValue(SenderId, out var echo))
        {
            return;
        }

        _combatDirector.Replay(new ShotRequest(echo, origin, direction.Normalized()));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveCast(string skillId, Vector2 origin, Vector2 direction, Vector2 aimPosition)
    {
        var isValid = origin.IsFinite() && direction.IsFinite() && aimPosition.IsFinite()
            && !direction.IsZeroApprox();
        if (!isValid || !_echoes.TryGetValue(SenderId, out var echo))
        {
            return;
        }

        if (_catalog.FindSkill(skillId) is not { } skill)
        {
            return;
        }

        var profile = echo.Character.Skills.CreateProfile(skill);
        echo.ShowSkill(profile, direction);
        _combatDirector.Replay(new SkillCast(echo, profile, origin, direction.Normalized(), aimPosition));
        if (Presence.NearbyPlayers.TryGetValue(SenderId, out var remotePlayer))
        {
            remotePlayer.ShowSkill(skill, echo.SkillMotionSeconds, direction);
        }
    }

    private void ShareShot(ShotRequest request)
    {
        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(memberId, MethodName.ReceiveShot, request.Origin, request.Direction);
        }
    }

    private void ShareCast(SkillCast cast)
    {
        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(
                memberId,
                MethodName.ReceiveCast,
                cast.Profile.Skill.Id,
                cast.Origin,
                cast.Direction,
                cast.AimPosition);
        }
    }

    private void ShareLoadoutInTime(double elapsedSeconds)
    {
        _loadoutCountdown -= elapsedSeconds;
        if (!_isLoadoutOutdated || _loadoutCountdown > 0d || _room.MemberNames.Count == 0)
        {
            return;
        }

        _loadoutCountdown = LoadoutIntervalSeconds;
        if (TryRefreshLoadout())
        {
            SendLoadoutToEveryone();
        }
    }

    private void SendLoadoutToEveryone()
    {
        foreach (var memberId in _room.MemberNames.Keys)
        {
            SendLoadout(memberId);
        }
    }

    private bool TryRefreshLoadout()
    {
        _isLoadoutOutdated = false;
        var serializedLoadout = _loadoutSerializer.Serialize(_player.Character);
        if (serializedLoadout == _sharedLoadout)
        {
            return false;
        }

        _sharedLoadout = serializedLoadout;
        return true;
    }

    private void GreetMember(int memberId)
    {
        if (TryRefreshLoadout())
        {
            SendLoadoutToEveryone();
            return;
        }

        SendLoadout(memberId);
    }

    private void SendLoadout(int memberId)
    {
        RpcId(memberId, MethodName.ReceiveLoadout, _sharedLoadout);
    }

    private void RefreshEcho(int memberId)
    {
        var canEcho = Presence.NearbyPlayers.ContainsKey(memberId) && _loadouts.ContainsKey(memberId);
        if (!canEcho || _echoes.ContainsKey(memberId))
        {
            return;
        }

        var echo = _playerScene.Instantiate<Player>();
        echo.InitializeEcho(new Character(_loadouts[memberId], _catalog), _catalog);
        _actors.AddChild(echo);
        echo.Shadow(Presence.NearbyPlayers[memberId].GlobalPosition);
        _echoes[memberId] = echo;
        _minionChannel.Watch(memberId, echo);
    }

    private void RemoveEcho(int memberId)
    {
        if (!_echoes.Remove(memberId, out var echo))
        {
            return;
        }

        echo.QueueFree();
    }

    private void ForgetMember(int memberId)
    {
        _loadouts.Remove(memberId);
        RemoveEcho(memberId);
    }

    private void ForgetEveryone()
    {
        foreach (var memberId in _loadouts.Keys.ToList())
        {
            ForgetMember(memberId);
        }
    }
}
