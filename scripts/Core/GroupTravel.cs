using ArpgBase.Interface;
using ArpgBase.Online;
using ArpgBase.Players;
using ArpgBase.Rifts;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class GroupTravel(
    GameCatalog catalog,
    RiftPlanner riftPlanner,
    ZoneNavigator navigator,
    GameRoom room,
    Player player,
    Action<Action> travel,
    Action<string> announce)
{
    private const string TownPlacePrefix = "town:";

    private Zone? _expeditionZone;
    private bool _isJoining;

    public bool IsAtOwnDifficulty => navigator.CurrentVisit.Difficulty == player.Character.World.Difficulty;

    private ExpeditionChannel Expedition => room.Expedition;
    private bool IsInExpedition => _expeditionZone is not null && navigator.CurrentZone == _expeditionZone;
    private bool IsExpeditionSuspended => _expeditionZone is not null && navigator.ZoneBehindPortal == _expeditionZone;

    public bool IsInGroupMap => IsInSharedMap(navigator.CurrentZone);

    public void Initialize()
    {
        Expedition.Initialize(room, LocateLeader);
        Expedition.Started += HandleExpeditionStarted;
        Expedition.JoinApproved += Join;
        Expedition.Abandoned += HandleExpeditionAbandoned;
        room.Closing += ForgetGroupMap;
    }

    public bool CanEnterOnOwn(ZoneDefinition destination)
    {
        if (destination.IsTown || !room.IsGuest)
        {
            return true;
        }

        announce(Localize($"Na sala, {Expedition.LeaderName} escolhe o mapa. Aperte P e use Ir até o grupo."));
        return false;
    }

    public void HandleZoneEntered(Zone zone)
    {
        if (room.IsGuest)
        {
            AccompanyGroup(zone);
        }
        else
        {
            LeadGroup(zone);
        }

        room.Presence.EnterPlace(DescribePlace(zone));
        room.Horde.EnterZone(DescribeHordeRole(zone), Expedition.ActiveId ?? 0, navigator.CurrentVisit.Difficulty);
        room.Mechanics.EnterZone(DescribeHordeRole(zone), Expedition.ActiveId ?? 0);
    }

    private Vector2 LocateLeader()
    {
        return IsInExpedition ? player.GlobalPosition : navigator.SuspendedPlayerPosition ?? player.GlobalPosition;
    }

    private void LeadGroup(Zone zone)
    {
        if (zone.Definition.IsTown)
        {
            EndLeadUnlessSuspended();
            return;
        }

        if (zone == _expeditionZone)
        {
            return;
        }

        _expeditionZone = zone;
        var visit = navigator.CurrentVisit;
        Expedition.Begin(zone.Definition.Id, visit.Difficulty.Id, visit.Seed, player.GlobalPosition, visit.Rift);
    }

    private void EndLeadUnlessSuspended()
    {
        if (IsExpeditionSuspended)
        {
            return;
        }

        _expeditionZone = null;
        Expedition.End();
    }

    private void AccompanyGroup(Zone zone)
    {
        if (_isJoining)
        {
            _isJoining = false;
            _expeditionZone = zone;
            return;
        }

        if (zone == _expeditionZone || (zone.Definition.IsTown && IsExpeditionSuspended))
        {
            return;
        }

        _expeditionZone = null;
        Expedition.Leave();
    }

    private string DescribePlace(Zone zone)
    {
        if (zone.Definition.IsTown)
        {
            return TownPlacePrefix + zone.Definition.Id;
        }

        return IsInExpedition && Expedition.ActiveId is { } expeditionId
            ? Online.Expedition.DescribePlace(expeditionId)
            : string.Empty;
    }

    private HordeRole DescribeHordeRole(Zone zone)
    {
        return IsInSharedMap(zone) ? HordeRole.Shared : HordeRole.Local;
    }

    private bool IsInSharedMap(Zone zone) => !zone.Definition.IsTown && IsInExpedition && room.IsOpen;

    private void HandleExpeditionStarted(Expedition expedition, int previousId, Vector2 leaderPosition)
    {
        if (IsInExpedition && Expedition.JoinedId == previousId)
        {
            Join(expedition, leaderPosition);
            return;
        }

        ReleaseSuspendedGroupMap();
        announce(Localize($"{Expedition.LeaderName} entrou em {DescribeDestination(expedition)}. Aperte P e use Ir até o grupo."));
    }

    private string DescribeDestination(Expedition expedition)
    {
        if (expedition.Rift is { } rift && RiftZones.IsBossArena(expedition.ZoneId))
        {
            return Localize($"a luta contra o {RiftTexts.DescribeBossFight(rift)}");
        }

        if (expedition.Rift is { } riftTicket)
        {
            return Localize($"uma Fenda nível {riftTicket.Level}");
        }

        return catalog.FindZone(expedition.ZoneId)?.Name ?? Localize("um mapa");
    }

    private void Join(Expedition expedition, Vector2 leaderPosition)
    {
        if (ResolveVisit(expedition) is not { } resolved)
        {
            return;
        }

        var (destination, visit) = resolved;
        travel(() =>
        {
            _isJoining = true;
            Expedition.MarkJoined(expedition.Id);
            navigator.Enter(destination, false, visit, leaderPosition);
        });
    }

    private (ZoneDefinition Destination, ZoneVisit Visit)? ResolveVisit(Expedition expedition)
    {
        if (expedition.Rift is { } bossTicket && RiftZones.IsBossArena(expedition.ZoneId))
        {
            return riftPlanner.PlanBossFight(bossTicket, expedition.Seed) is { } fight
                ? (fight.Arena, fight.CreateVisit(true))
                : null;
        }

        if (expedition.Rift is { } rift)
        {
            var plan = riftPlanner.Plan(rift, expedition.Seed);
            return plan.Resolve(expedition.ZoneId) is { } riftZone ? (riftZone, plan.CreateVisit(true)) : null;
        }

        if (catalog.FindZone(expedition.ZoneId) is not { IsTown: false } destination)
        {
            return null;
        }

        var visit = new ZoneVisit(
            expedition.Seed, catalog.GetDifficultyOrDefault(expedition.DifficultyId), HasHostMonsters: true);
        return (destination, visit);
    }

    private void HandleExpeditionAbandoned()
    {
        if (!IsInExpedition)
        {
            ReleaseSuspendedGroupMap();
            return;
        }

        _expeditionZone = null;
        var town = catalog.GetTownOfAct(navigator.CurrentZone.Definition.Act);
        announce(Localize($"{Expedition.LeaderName} saiu do mapa. Voltando para {town.Name}."));
        travel(() => navigator.Enter(town, false));
    }

    private void ReleaseSuspendedGroupMap()
    {
        if (!IsExpeditionSuspended)
        {
            return;
        }

        _expeditionZone = null;
        Expedition.Leave();
        navigator.DiscardSuspendedZone();
        navigator.CurrentZone.CloseTownPortal();
    }

    private void ForgetGroupMap()
    {
        if (room.IsHost)
        {
            return;
        }

        _expeditionZone = null;
    }
}
