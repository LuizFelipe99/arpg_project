using ArpgBase.Combat;
using ArpgBase.Combat.Hazards;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Online;

public partial class BossFightChannel : Node
{
    private const int MaximumAnnouncementLength = 200;

    private GameRoom _room = null!;
    private HazardField _hazards = null!;
    private EnemyHorde _horde = null!;
    private BossFightState _sentFight;

    private HordeChannel Horde => _room.Horde;
    private TownPresence Presence => _room.Presence;
    private bool IsFromAuthority => Horde.IsMirroring && Multiplayer.GetRemoteSenderId() == Horde.AuthorityId;

    public void Initialize(GameRoom room, HazardField hazards, EnemyHorde horde)
    {
        _room = room;
        _hazards = hazards;
        _horde = horde;
        hazards.Added += ShareHazard;
        horde.BossAnnounced += ShareAnnouncement;
        Presence.RemotePlayerArrived += (_, _) => _sentFight = default;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Horde.IsLeading || _horde.Boss is not { IsAlive: true } boss)
        {
            return;
        }

        var fight = boss.DescribeFight();
        if (fight == _sentFight)
        {
            return;
        }

        _sentFight = fight;
        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(
                memberId,
                MethodName.ReceiveFight,
                boss.NetworkId,
                fight.Phase,
                fight.IsVulnerable,
                fight.IsSubmerged,
                fight.Heat);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveHazard(int element, int kind, float[] numbers, Vector2[] points, Color tint, bool flag)
    {
        if (!IsFromAuthority || !Enum.IsDefined((HazardKind)kind) || !Enum.IsDefined((Element)element) || _hazards.Layout is null)
        {
            return;
        }

        var message = new HazardMessage((HazardKind)kind, numbers, points, tint, flag);
        if (HazardCodec.Decode(message, _hazards.Layout) is not { } hazard)
        {
            return;
        }

        _hazards.Add(hazard, (Element)element);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveFight(
        int networkId, int phase, bool isVulnerable, bool isSubmerged, float heat)
    {
        if (!IsFromAuthority || !float.IsFinite(heat) || _horde.FindByNetworkId(networkId) is not Boss boss)
        {
            return;
        }

        boss.MirrorFight(new BossFightState(phase, isVulnerable, isSubmerged, Mathf.Clamp(heat, 0f, 1f)));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveAnnouncement(string message)
    {
        if (!IsFromAuthority || _horde.Boss is not { } boss)
        {
            return;
        }

        boss.Announce(message.Left(MaximumAnnouncementLength));
    }

    private void ShareHazard(IHazard hazard, Element element)
    {
        if (!Horde.IsLeading)
        {
            return;
        }

        var message = hazard.Describe();
        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(
                memberId,
                MethodName.ReceiveHazard,
                (int)element,
                (int)message.Kind,
                message.Numbers,
                message.Points,
                message.Tint,
                message.Flag);
        }
    }

    private void ShareAnnouncement(string message)
    {
        if (!Horde.IsLeading)
        {
            return;
        }

        foreach (var memberId in Presence.NearbyPlayers.Keys)
        {
            RpcId(memberId, MethodName.ReceiveAnnouncement, message);
        }
    }
}
