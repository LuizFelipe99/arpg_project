using ArpgBase.Online;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Core;

public sealed class GroupTravel(
    GameCatalog catalog,
    ZoneNavigator navigator,
    GameRoom room,
    Player player,
    Action<Action> travel,
    Action<string> announce)
{
    private const string TownPlacePrefix = "town:";
    private const string MapPlacePrefix = "map:";

    private Zone? _expeditionZone;
    private bool _isJoining;

    public bool IsAtOwnDifficulty => navigator.CurrentVisit.Difficulty == player.Character.World.Difficulty;

    private ExpeditionChannel Expedition => room.Expedition;
    private bool IsInExpedition => _expeditionZone is not null && navigator.CurrentZone == _expeditionZone;
    private bool IsExpeditionSuspended => _expeditionZone is not null && navigator.ZoneBehindPortal == _expeditionZone;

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

        announce($"Na sala, {Expedition.LeaderName} escolhe o mapa. Aperte P e use Ir até o grupo.");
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
        Expedition.Begin(zone.Definition.Id, visit.Difficulty.Id, visit.Seed, player.GlobalPosition);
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

        return IsInExpedition && Expedition.ActiveId is { } expeditionId ? MapPlacePrefix + expeditionId : string.Empty;
    }

    private HordeRole DescribeHordeRole(Zone zone)
    {
        if (zone.Definition.Kind != ZoneKind.Hunt || !IsInExpedition)
        {
            return HordeRole.Local;
        }

        if (room.IsGuest)
        {
            return HordeRole.Replica;
        }

        return room.IsHost ? HordeRole.Host : HordeRole.Local;
    }

    private void HandleExpeditionStarted(Expedition expedition, int previousId, Vector2 leaderPosition)
    {
        if (IsInExpedition && Expedition.JoinedId == previousId)
        {
            Join(expedition, leaderPosition);
            return;
        }

        ReleaseSuspendedGroupMap();
        var zoneName = catalog.FindZone(expedition.ZoneId)?.Name ?? "um mapa";
        announce($"{Expedition.LeaderName} entrou em {zoneName}. Aperte P e use Ir até o grupo.");
    }

    private void Join(Expedition expedition, Vector2 leaderPosition)
    {
        if (catalog.FindZone(expedition.ZoneId) is not { IsTown: false } destination)
        {
            return;
        }

        var visit = new ZoneVisit(
            expedition.Seed, catalog.GetDifficultyOrDefault(expedition.DifficultyId), HasHostMonsters: true);
        travel(() =>
        {
            _isJoining = true;
            Expedition.MarkJoined(expedition.Id);
            navigator.Enter(destination, false, visit, leaderPosition);
        });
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
        announce($"{Expedition.LeaderName} saiu do mapa. Voltando para {town.Name}.");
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
