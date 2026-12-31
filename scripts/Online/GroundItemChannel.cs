using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public partial class GroundItemChannel : Node
{
    private const int LeaderId = 1;
    private const ulong LifetimeMs = 600_000;
    private const double CleanupIntervalSeconds = 1d;
    private const int MaximumItemsPerMember = 200;

    private readonly Dictionary<int, GroundItem> _groundItems = [];
    private readonly Dictionary<int, GroundItem> _pendingReleases = [];
    private readonly Dictionary<int, LootDrop> _visibleDrops = [];
    private readonly Dictionary<int, Guid> _visibleItemIds = [];
    private readonly HashSet<Guid> _offeredItemIds = [];
    private readonly HashSet<Guid> _requestedItemIds = [];

    private GameRoom _room = null!;
    private LootSpawner _lootSpawner = null!;
    private Player _player = null!;
    private TradeOfferSerializer _serializer = null!;
    private IActionRunner _actions = null!;
    private Action _saveCharacter = null!;
    private int _lastGroundItemId;
    private double _cleanupCountdown;

    public bool IsSharing => _room.IsOpen && OwnPlaceKey.Length > 0;

    private string OwnPlaceKey => _room.Presence.OwnPlaceKey;
    private int OwnId => Multiplayer.GetUniqueId();
    private int SenderId => Multiplayer.GetRemoteSenderId();
    private Character Character => _player.Character;

    public void Initialize(
        GameRoom room,
        LootSpawner lootSpawner,
        Player player,
        GameCatalog catalog,
        IActionRunner actions,
        Action saveCharacter)
    {
        _actions = actions;
        _room = room;
        _lootSpawner = lootSpawner;
        _player = player;
        _serializer = new TradeOfferSerializer(catalog);
        _saveCharacter = saveCharacter;
        lootSpawner.SharedItemClaimed += RequestPickup;
        room.Presence.OwnPlaceChanged += ShowItemsOfOwnPlace;
        room.Closing += ForgetEverything;
    }

    public void Offer(ItemInstance item)
    {
        var position = _lootSpawner.ChooseDropPosition(_player);
        var serializedItem = _serializer.Serialize([item]);
        _lootSpawner.WarnAboutDroppedItems(_player);
        if (_room.IsHost)
        {
            AcceptOffer(OwnId, OwnPlaceKey, serializedItem, position);
            return;
        }

        _offeredItemIds.Add(item.Id);
        RpcId(LeaderId, MethodName.ReceiveOffer, OwnPlaceKey, serializedItem, position);
    }

    public override void _Process(double delta)
    {
        _cleanupCountdown -= delta;
        if (!_room.IsHost || _cleanupCountdown > 0d)
        {
            return;
        }

        _cleanupCountdown = CleanupIntervalSeconds;
        var now = Time.GetTicksMsec();
        ForgetExpiredReleases(now);
        var abandonedIds = _groundItems.Values
            .Where(groundItem => groundItem.ExpiresAtMs <= now || !IsAnyoneAt(groundItem.PlaceKey))
            .Select(groundItem => groundItem.Id)
            .ToList();
        foreach (var groundItemId in abandonedIds)
        {
            Withdraw(groundItemId);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveOffer(string placeKey, string serializedItem, Vector2 position)
    {
        if (!_room.IsHost)
        {
            return;
        }

        AcceptOffer(SenderId, placeKey, serializedItem, position);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveReleaseRequest(int groundItemId, string serializedItem)
    {
        var offeredItem = _serializer.Deserialize(serializedItem).FirstOrDefault();
        if (SenderId != LeaderId || offeredItem is null || !_offeredItemIds.Remove(offeredItem.Id))
        {
            return;
        }

        Release(groundItemId, serializedItem);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveReleased(int groundItemId)
    {
        var isOwner = _pendingReleases.TryGetValue(groundItemId, out var groundItem) && groundItem.OwnerId == SenderId;
        if (!_room.IsHost || !isOwner)
        {
            return;
        }

        Publish(groundItemId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveSpawn(int groundItemId, string placeKey, string serializedItem, Vector2 position)
    {
        if (SenderId != LeaderId)
        {
            return;
        }

        Show(new GroundItem(groundItemId, LeaderId, placeKey, serializedItem, position, 0));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveRemoval(int groundItemId)
    {
        if (SenderId != LeaderId)
        {
            return;
        }

        Hide(groundItemId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceivePickupRequest(int groundItemId)
    {
        if (!_room.IsHost)
        {
            return;
        }

        GrantPickup(SenderId, groundItemId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceivePickupGrant(string serializedItem)
    {
        var grantedItem = _serializer.Deserialize(serializedItem).FirstOrDefault();
        if (SenderId != LeaderId || grantedItem is null || !_requestedItemIds.Remove(grantedItem.Id))
        {
            return;
        }

        Collect(serializedItem);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceivePlaceRequest(string placeKey)
    {
        if (!_room.IsHost || !_room.Presence.FindMembersAt(placeKey).Contains(SenderId))
        {
            return;
        }

        foreach (var groundItem in _groundItems.Values.Where(groundItem => groundItem.PlaceKey == placeKey))
        {
            SendSpawn(SenderId, groundItem);
        }
    }

    private void AcceptOffer(int ownerId, string placeKey, string serializedItem, Vector2 position)
    {
        var isPlaceValid = placeKey.Length > 0 && (ownerId == OwnId ? placeKey == OwnPlaceKey : IsMemberAt(ownerId, placeKey));
        if (!isPlaceValid || CountItemsOf(ownerId) >= MaximumItemsPerMember || !position.IsFinite() || _serializer.Deserialize(serializedItem).Count != 1)
        {
            return;
        }

        var groundItem = new GroundItem(
            ++_lastGroundItemId, ownerId, placeKey, serializedItem, position, Time.GetTicksMsec() + LifetimeMs);
        _pendingReleases[groundItem.Id] = groundItem;
        if (ownerId == OwnId)
        {
            Release(groundItem.Id, serializedItem);
            return;
        }

        RpcId(ownerId, MethodName.ReceiveReleaseRequest, groundItem.Id, serializedItem);
    }

    private async void Release(int groundItemId, string serializedItem)
    {
        var offeredItem = _serializer.Deserialize(serializedItem).FirstOrDefault();
        var ownedItem = Character.Inventory.FirstOrDefault(item => item.Id == offeredItem?.Id);
        if (ownedItem is null)
        {
            return;
        }

        if (GameSession.IsOnline)
        {
            var outcome = await _actions.RunAsync(new DropItem(ownedItem.Id));
            if (!outcome.IsCompleted)
            {
                _player.RaiseMessage(outcome.FailureReason);
                return;
            }
        }

        Character.Discard(ownedItem);
        _saveCharacter();
        if (!_room.IsOpen)
        {
            return;
        }

        if (_room.IsHost)
        {
            Publish(groundItemId);
            return;
        }

        RpcId(LeaderId, MethodName.ReceiveReleased, groundItemId);
    }

    private void Publish(int groundItemId)
    {
        if (!_pendingReleases.Remove(groundItemId, out var groundItem))
        {
            return;
        }

        _groundItems[groundItemId] = groundItem;
        foreach (var memberId in _room.Presence.FindMembersAt(groundItem.PlaceKey))
        {
            SendSpawn(memberId, groundItem);
        }

        Show(groundItem);
    }

    private void SendSpawn(int memberId, GroundItem groundItem)
    {
        RpcId(
            memberId,
            MethodName.ReceiveSpawn,
            groundItem.Id,
            groundItem.PlaceKey,
            groundItem.SerializedItem,
            groundItem.Position);
    }

    private void RequestPickup(int groundItemId)
    {
        if (Character.IsInventoryFull)
        {
            _player.RaiseMessage(Localize("Mochila cheia"));
            return;
        }

        if (_room.IsHost)
        {
            GrantPickup(OwnId, groundItemId);
            return;
        }

        if (!_visibleItemIds.TryGetValue(groundItemId, out var itemId))
        {
            return;
        }

        _requestedItemIds.Add(itemId);
        RpcId(LeaderId, MethodName.ReceivePickupRequest, groundItemId);
    }

    private void GrantPickup(int memberId, int groundItemId)
    {
        if (!_groundItems.TryGetValue(groundItemId, out var groundItem))
        {
            return;
        }

        var isNearby = memberId == OwnId ? groundItem.PlaceKey == OwnPlaceKey : IsMemberAt(memberId, groundItem.PlaceKey);
        if (!isNearby)
        {
            return;
        }

        Withdraw(groundItemId);
        if (memberId == OwnId)
        {
            Collect(groundItem.SerializedItem);
            return;
        }

        RpcId(memberId, MethodName.ReceivePickupGrant, groundItem.SerializedItem);
    }

    private void Withdraw(int groundItemId)
    {
        if (!_groundItems.Remove(groundItemId))
        {
            return;
        }

        foreach (var memberId in _room.MemberNames.Keys)
        {
            RpcId(memberId, MethodName.ReceiveRemoval, groundItemId);
        }

        Hide(groundItemId);
    }

    private void Collect(string serializedItem)
    {
        if (_serializer.Deserialize(serializedItem).FirstOrDefault() is not { } item)
        {
            return;
        }

        if (GameSession.IsOnline)
        {
            CollectFromServer(item);
            return;
        }

        if (!Character.TryCollect(item))
        {
            _lootSpawner.DropNear(_player, item);
            return;
        }

        _lootSpawner.CelebrateCollection(_player, item);
        _saveCharacter();
    }

    private async void CollectFromServer(ItemInstance item)
    {
        var outcome = await _actions.RunAsync(new PickUpItem(item.Id));
        if (outcome.Item is not { } collectedItem)
        {
            _player.RaiseMessage(outcome.FailureReason);
            return;
        }

        _lootSpawner.CelebrateCollection(_player, collectedItem);
        _saveCharacter();
    }

    private void Show(GroundItem groundItem)
    {
        var isVisible = groundItem.PlaceKey == OwnPlaceKey && !_visibleDrops.ContainsKey(groundItem.Id);
        if (!isVisible || _serializer.Deserialize(groundItem.SerializedItem).FirstOrDefault() is not { } item)
        {
            return;
        }

        _visibleItemIds[groundItem.Id] = item.Id;
        _visibleDrops[groundItem.Id] = _lootSpawner.PlaceSharedItem(groundItem.Id, item, groundItem.Position);
    }

    private void Hide(int groundItemId)
    {
        _visibleItemIds.Remove(groundItemId);
        if (!_visibleDrops.Remove(groundItemId, out var lootDrop) || !IsInstanceValid(lootDrop))
        {
            return;
        }

        lootDrop.QueueFree();
    }

    private void ShowItemsOfOwnPlace()
    {
        foreach (var groundItemId in _visibleDrops.Keys.ToList())
        {
            Hide(groundItemId);
        }

        if (!IsSharing)
        {
            return;
        }

        if (!_room.IsHost)
        {
            RpcId(LeaderId, MethodName.ReceivePlaceRequest, OwnPlaceKey);
            return;
        }

        foreach (var groundItem in _groundItems.Values)
        {
            Show(groundItem);
        }
    }

    private int CountItemsOf(int ownerId)
    {
        return _groundItems.Values.Concat(_pendingReleases.Values).Count(groundItem => groundItem.OwnerId == ownerId);
    }

    private void ForgetExpiredReleases(ulong now)
    {
        var expiredIds = _pendingReleases.Values
            .Where(groundItem => groundItem.ExpiresAtMs <= now)
            .Select(groundItem => groundItem.Id)
            .ToList();
        expiredIds.ForEach(groundItemId => _pendingReleases.Remove(groundItemId));
    }

    private bool IsAnyoneAt(string placeKey) => placeKey == OwnPlaceKey || _room.Presence.FindMembersAt(placeKey).Any();

    private bool IsMemberAt(int memberId, string placeKey) => _room.Presence.FindMembersAt(placeKey).Contains(memberId);

    private void ForgetEverything()
    {
        _groundItems.Clear();
        _pendingReleases.Clear();
        _offeredItemIds.Clear();
        _requestedItemIds.Clear();
        foreach (var groundItemId in _visibleDrops.Keys.ToList())
        {
            Hide(groundItemId);
        }
    }
}
