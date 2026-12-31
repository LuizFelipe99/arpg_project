using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Online;

public partial class MapMechanicChannel : Node
{
    private const int LeaderId = 1;
    private const int MaximumTreasureRolls = 20;
    private const float MaximumGoldMultiplier = 100f;
    private const float MaximumExtraRarityBonus = 5f;

    private readonly Dictionary<int, GuardedChest> _trackedChests = [];
    private readonly Dictionary<int, GuardedChest> _mirroredChests = [];

    private GameRoom _room = null!;
    private ZoneNavigator _navigator = null!;
    private GameCatalog _catalog = null!;
    private LootSpawner _lootSpawner = null!;
    private HordeRole _role = HordeRole.Local;
    private int _expeditionId;
    private int _lastNetworkId;

    public event Action<MapMechanicSite>? MirroredMechanicCompleted;

    private int SenderId => Multiplayer.GetRemoteSenderId();
    private bool IsVisitingGroupMap => _room.IsGuest && _role == HordeRole.Shared;

    public void Initialize(GameRoom room, ZoneNavigator navigator, GameCatalog catalog, LootSpawner lootSpawner)
    {
        _room = room;
        _navigator = navigator;
        _catalog = catalog;
        _lootSpawner = lootSpawner;
        room.Closing += RemoveMirroredChests;
    }

    public void Track(GuardedChest chest)
    {
        ForgetDismantledChests();
        chest.NetworkId = ++_lastNetworkId;
        chest.ProgressChanged += ShareProgress;
        _trackedChests[chest.NetworkId] = chest;
    }

    public void EnterZone(HordeRole role, int expeditionId)
    {
        _role = role;
        if (!IsVisitingGroupMap)
        {
            return;
        }

        if (expeditionId != _expeditionId)
        {
            _mirroredChests.Clear();
        }

        _expeditionId = expeditionId;
        RpcId(LeaderId, MethodName.ReceiveChestsRequest, expeditionId);
    }

    public void ShareTreasure(Vector2 position, TreasureDrop treasure)
    {
        if (!_room.IsHost || _room.Expedition.Current is not { } expedition)
        {
            return;
        }

        foreach (var memberId in _room.Presence.NearbyPlayers.Keys)
        {
            RpcId(
                memberId,
                MethodName.ReceiveTreasure,
                expedition.Id,
                position,
                treasure.ItemCount,
                (int)treasure.Quality,
                treasure.GoldMultiplier,
                treasure.EssenceRolls,
                treasure.ExtraRarityBonus);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveChestsRequest(int expeditionId)
    {
        if (!_room.IsHost || !_room.MemberNames.ContainsKey(SenderId) || _room.Expedition.Current?.Id != expeditionId)
        {
            return;
        }

        ForgetDismantledChests();
        foreach (var chest in _trackedChests.Values)
        {
            SendChest(SenderId, expeditionId, chest);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveChest(
        int expeditionId, int networkId, string rarityId, Vector2I cell, int state, int calledWaves)
    {
        var isExpected = SenderId == LeaderId && IsVisitingGroupMap && expeditionId == _expeditionId;
        if (!isExpected || !Enum.IsDefined((GuardedChestState)state) || calledWaves < 0)
        {
            return;
        }

        var progress = new GuardedChestProgress((GuardedChestState)state, calledWaves);
        if (_mirroredChests.TryGetValue(networkId, out var knownChest) && IsInstanceValid(knownChest))
        {
            knownChest.Follow(progress);
            return;
        }

        PlaceMirroredChest(networkId, rarityId, cell, progress);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveOpening(int expeditionId, int networkId)
    {
        var isExpected = _room.IsHost && _room.Expedition.Current?.Id == expeditionId
            && _room.Presence.NearbyPlayers.ContainsKey(SenderId);
        if (!isExpected || !_trackedChests.TryGetValue(networkId, out var chest) || !IsInstanceValid(chest))
        {
            return;
        }

        chest.Open();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveTreasure(
        int expeditionId,
        Vector2 position,
        int itemCount,
        int quality,
        float goldMultiplier,
        int essenceRolls,
        float extraRarityBonus)
    {
        var isExpected = SenderId == LeaderId && IsVisitingGroupMap && expeditionId == _expeditionId;
        var isValid = position.IsFinite() && float.IsFinite(goldMultiplier) && float.IsFinite(extraRarityBonus)
            && Enum.IsDefined((LootQuality)quality);
        if (!isExpected || !isValid)
        {
            return;
        }

        var difficulty = _navigator.CurrentVisit.Difficulty;
        var treasure = new TreasureDrop(
            difficulty.GetLevel(_navigator.CurrentZone.Definition),
            difficulty,
            Math.Clamp(itemCount, 0, MaximumTreasureRolls),
            (LootQuality)quality,
            Mathf.Clamp(goldMultiplier, 0f, MaximumGoldMultiplier),
            Math.Clamp(essenceRolls, 0, MaximumTreasureRolls))
        {
            ExtraRarityBonus = Mathf.Clamp(extraRarityBonus, 0f, MaximumExtraRarityBonus)
        };
        _lootSpawner.DropTreasure(position, treasure);
    }

    private void PlaceMirroredChest(int networkId, string rarityId, Vector2I cell, GuardedChestProgress progress)
    {
        var rules = _catalog.MapMechanics.GuardedChest;
        var zone = _navigator.CurrentZone;
        var tier = rules.Tiers.FirstOrDefault(candidate => candidate.RarityId == rarityId);
        if (tier is null || !zone.Layout.IsWalkable(cell))
        {
            return;
        }

        var mechanic = _catalog.MapMechanics.Mechanics.First(candidate => candidate.Kind == MapMechanicKind.GuardedChest);
        var chest = new GuardedChest { NetworkId = networkId };
        chest.PrepareMirror(rules, tier, _catalog.GetRarity(rarityId), Color.FromHtml(mechanic.ColorHex));
        chest.Restore(progress);
        chest.OpeningRequested += RequestOpening;
        chest.Completed += site => MirroredMechanicCompleted?.Invoke(site);
        zone.PlaceMechanic(chest, cell);
        _mirroredChests[networkId] = chest;
    }

    private void RequestOpening(GuardedChest chest)
    {
        if (!_room.Presence.NearbyPlayers.ContainsKey(LeaderId))
        {
            _room.Notify(Localize($"Espere {_room.Expedition.LeaderName} voltar ao mapa para abrir o Strongbox."));
            return;
        }

        RpcId(LeaderId, MethodName.ReceiveOpening, _expeditionId, chest.NetworkId);
    }

    private void ShareProgress(GuardedChest chest)
    {
        if (!_room.IsHost || _room.Expedition.Current is not { } expedition)
        {
            return;
        }

        foreach (var memberId in _room.Presence.NearbyPlayers.Keys)
        {
            SendChest(memberId, expedition.Id, chest);
        }
    }

    private void SendChest(int memberId, int expeditionId, GuardedChest chest)
    {
        RpcId(
            memberId,
            MethodName.ReceiveChest,
            expeditionId,
            chest.NetworkId,
            chest.RarityId ?? string.Empty,
            ZoneLayout.ToCell(chest.Position),
            (int)chest.Progress.State,
            chest.Progress.CalledWaves);
    }

    private void ForgetDismantledChests()
    {
        var dismantledIds = _trackedChests
            .Where(entry => !IsInstanceValid(entry.Value) || entry.Value.IsQueuedForDeletion())
            .Select(entry => entry.Key)
            .ToList();
        dismantledIds.ForEach(networkId => _trackedChests.Remove(networkId));
    }

    private void RemoveMirroredChests()
    {
        foreach (var chest in _mirroredChests.Values.Where(IsInstanceValid))
        {
            chest.QueueFree();
        }

        _mirroredChests.Clear();
    }
}
