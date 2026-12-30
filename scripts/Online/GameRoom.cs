using ArpgBase.Chat;
using ArpgBase.Core;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public partial class GameRoom : Node
{
    private const int Port = 24545;
    private const int ProtocolVersion = 39;
    private const int LeaderId = 1;
    private const int MaximumGuestCount = 3;
    private const int MaximumNameLength = 16;
    private const double IntroductionSeconds = 10d;

    private readonly Dictionary<int, string> _memberNames = [];

    private Character _character = null!;
    private bool _isInitialized;

    public event Action? Changed;
    public event Action<string>? Notified;
    public event Action<int>? MemberJoined;
    public event Action<int>? MemberLeft;
    public event Action? Closing;

    public bool IsOpen { get; private set; }
    public bool IsHost => IsOpen && Multiplayer.IsServer();
    public bool IsGuest => IsOpen && !Multiplayer.IsServer();
    public IReadOnlyDictionary<int, string> MemberNames => _memberNames;

    [Export] public TradeChannel Trading { get; private set; } = null!;
    [Export] public TownPresence Presence { get; private set; } = null!;
    [Export] public ExpeditionChannel Expedition { get; private set; } = null!;
    [Export] public HordeChannel Horde { get; private set; } = null!;
    [Export] public CombatEchoChannel Echoes { get; private set; } = null!;
    [Export] public GroundItemChannel GroundItems { get; private set; } = null!;
    [Export] public BossFightChannel BossFight { get; private set; } = null!;

    public RiftChannel Rifts { get; private set; } = null!;
    public MapMechanicChannel Mechanics { get; private set; } = null!;
    public HordeSnapshotChannel HordeSnapshots { get; private set; } = null!;
    public AllyStrikeChannel AllyStrikes { get; private set; } = null!;
    public MemberVitalsChannel Vitals { get; private set; } = null!;
    public RoomChatChannel Chat { get; private set; } = null!;

    public void Initialize(Character character)
    {
        _character = character;
        Rifts = new RiftChannel { Name = "RiftChannel" };
        AddChild(Rifts);
        Rifts.Initialize(this);
        Mechanics = new MapMechanicChannel { Name = "MapMechanicChannel" };
        AddChild(Mechanics);
        HordeSnapshots = new HordeSnapshotChannel { Name = "HordeSnapshotChannel" };
        AddChild(HordeSnapshots);
        AllyStrikes = new AllyStrikeChannel { Name = "AllyStrikeChannel" };
        AddChild(AllyStrikes);
        Vitals = new MemberVitalsChannel { Name = "MemberVitalsChannel" };
        AddChild(Vitals);
        Chat = new RoomChatChannel { Name = "RoomChatChannel" };
        AddChild(Chat);
        Chat.Initialize(this);
        _isInitialized = true;
        Multiplayer.PeerConnected += GreetMember;
        Multiplayer.PeerDisconnected += ForgetMember;
        Multiplayer.ConnectedToServer += HandleConnection;
        Multiplayer.ConnectionFailed += HandleConnectionFailure;
        Multiplayer.ServerDisconnected += HandleHostDeparture;
    }

    public override void _ExitTree()
    {
        if (!_isInitialized)
        {
            return;
        }

        Multiplayer.PeerConnected -= GreetMember;
        Multiplayer.PeerDisconnected -= ForgetMember;
        Multiplayer.ConnectedToServer -= HandleConnection;
        Multiplayer.ConnectionFailed -= HandleConnectionFailure;
        Multiplayer.ServerDisconnected -= HandleHostDeparture;
        Closing?.Invoke();
        Disconnect();
    }

    public void Host()
    {
        Disconnect();
        var peer = new ENetMultiplayerPeer();
        if (peer.CreateServer(Port, MaximumGuestCount) != Error.Ok)
        {
            Notify(Localize($"Não foi possível abrir a sala. A porta {Port} já está em uso?"));
            return;
        }

        Multiplayer.MultiplayerPeer = peer;
        IsOpen = true;
        Notify(Localize("Sala aberta. Passe um dos seus endereços para os amigos."));
    }

    public void Join(string address)
    {
        Disconnect();
        var peer = new ENetMultiplayerPeer();
        if (address.Length == 0 || peer.CreateClient(address, Port) != Error.Ok)
        {
            Notify(Localize("Endereço inválido."));
            return;
        }

        Multiplayer.MultiplayerPeer = peer;
        Notify(Localize("Conectando..."));
    }

    public void Leave()
    {
        Close(Localize("Você saiu da sala."));
    }

    public void Refresh()
    {
        Changed?.Invoke();
    }

    public void Notify(string message)
    {
        Notified?.Invoke(message);
        Changed?.Invoke();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveIntroduction(string memberName, int protocolVersion, bool isOnline)
    {
        var memberId = Multiplayer.GetRemoteSenderId();
        if (_memberNames.ContainsKey(memberId))
        {
            return;
        }

        var isCompatible = protocolVersion == ProtocolVersion && isOnline == GameSession.IsOnline;
        if (!isCompatible && !IsHost && memberId != LeaderId)
        {
            return;
        }

        if (protocolVersion != ProtocolVersion)
        {
            RefuseVersion(memberId);
            return;
        }

        if (isOnline != GameSession.IsOnline)
        {
            RefuseMode(memberId, isOnline);
            return;
        }

        _memberNames[memberId] = CleanName(memberName);
        MemberJoined?.Invoke(memberId);
        Notify(Localize($"{_memberNames[memberId]} está na sala."));
    }

    private void GreetMember(long memberId)
    {
        RpcId(memberId, MethodName.ReceiveIntroduction, _character.Name, ProtocolVersion, GameSession.IsOnline);
        if (Multiplayer.IsServer())
        {
            GetTree().CreateTimer(IntroductionSeconds).Timeout += () => DismissStranger((int)memberId);
        }
    }

    private static string CleanName(string memberName)
    {
        return ChatText.Clean(memberName) is { } cleanName ? cleanName.Left(MaximumNameLength) : Localize("Jogador");
    }

    private void DismissStranger(int memberId)
    {
        if (!IsInstanceValid(this) || !IsHost || _memberNames.ContainsKey(memberId) || !Multiplayer.GetPeers().Contains(memberId))
        {
            return;
        }

        Multiplayer.MultiplayerPeer.DisconnectPeer(memberId);
    }

    private void RefuseVersion(int memberId)
    {
        if (!Multiplayer.IsServer())
        {
            Close(Localize("Um jogador da sala está com outra versão do jogo."));
            return;
        }

        Multiplayer.MultiplayerPeer.DisconnectPeer(memberId);
        Notify(Localize("Um jogador da sala está com outra versão do jogo."));
    }

    private void RefuseMode(int memberId, bool isOnline)
    {
        if (Multiplayer.IsServer())
        {
            Multiplayer.MultiplayerPeer.DisconnectPeer(memberId);
            Notify(Localize($"Um jogador no modo {DescribeMode(isOnline)} tentou entrar. A sala é {DescribeMode(!isOnline)}."));
            return;
        }

        Close(Localize($"Esta sala é do modo {DescribeMode(isOnline)}, e você está no {DescribeMode(!isOnline)}."));
    }

    private static string DescribeMode(bool isOnline) => isOnline ? "online" : "offline";

    private void ForgetMember(long memberId)
    {
        MemberLeft?.Invoke((int)memberId);
        if (_memberNames.Remove((int)memberId, out var memberName))
        {
            Notify(Localize($"{memberName} saiu da sala."));
        }
    }

    private void HandleConnection()
    {
        IsOpen = true;
        Notify(Localize("Você entrou na sala."));
    }

    private void HandleConnectionFailure()
    {
        Close(Localize("Não foi possível conectar. Confira o endereço e se a sala está aberta."));
    }

    private void HandleHostDeparture()
    {
        Close(Localize("A sala foi fechada."));
    }

    private void Close(string message)
    {
        Closing?.Invoke();
        IsOpen = false;
        _memberNames.Clear();
        Disconnect();
        Notify(message);
    }

    private void Disconnect()
    {
        Multiplayer.MultiplayerPeer?.Close();
        Multiplayer.MultiplayerPeer = null;
    }
}
