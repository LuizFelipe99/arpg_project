using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Online;

public partial class TradeChannel : Node
{
    private const int MaximumPartnerChecks = 15;
    private const double PartnerCheckSeconds = 1d;

    private GameRoom _room = null!;
    private Character _character = null!;
    private TradeOfferSerializer _offerSerializer = null!;
    private IActionRunner _actions = null!;
    private Action _saveCharacter = null!;

    public TradeSession? Session { get; private set; }

    private int SenderId => Multiplayer.GetRemoteSenderId();

    public void Initialize(
        GameRoom room, Character character, GameCatalog catalog, IActionRunner actions, Action saveCharacter)
    {
        _actions = actions;
        _room = room;
        _character = character;
        _offerSerializer = new TradeOfferSerializer(catalog);
        _saveCharacter = saveCharacter;
        character.Changed += WithdrawMissingItems;
        room.Closing += Abandon;
        room.MemberLeft += HandleMemberDeparture;
    }

    public void Start(int partnerId)
    {
        if (Session?.PartnerId == partnerId || Session?.IsSettling == true)
        {
            return;
        }

        Stop();
        Session = new TradeSession(partnerId);
        RpcId(partnerId, MethodName.ReceiveRequest);
        _room.Notify(Localize($"Esperando {_room.MemberNames[partnerId]} aceitar a troca."));
    }

    public void Stop()
    {
        if (Session is not { IsSettling: false } session)
        {
            return;
        }

        Session = null;
        RpcId(session.PartnerId, MethodName.ReceiveEnd);
        _room.Notify(Localize("Você encerrou a troca."));
    }

    public void ToggleOffer(ItemInstance item)
    {
        if (Session?.TryToggle(item) != true)
        {
            return;
        }

        SendOffer(Session);
    }

    public void Confirm()
    {
        if (Session is not { CanConfirm: true } session)
        {
            return;
        }

        if (!_character.CanExchange(session.OwnOffer, session.PartnerOffer.Count))
        {
            _room.Notify(Localize("Sua mochila não tem espaço para esta troca."));
            return;
        }

        session.Confirm();
        RpcId(session.PartnerId, MethodName.ReceiveConfirmation, session.DescribeOwnAgreement());
        _room.Notify(Localize("Confirmado. Esperando o outro jogador."));
        SettleWhenAgreed(session);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveRequest()
    {
        if (!_room.MemberNames.TryGetValue(SenderId, out var memberName))
        {
            return;
        }

        if (FindSenderSession() is not { } session)
        {
            _room.Notify(Localize($"{memberName} quer trocar itens. Abra a sala (P) e clique no nome dele."));
            return;
        }

        RpcId(SenderId, MethodName.ReceiveAcceptance);
        WelcomePartner(session);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveAcceptance()
    {
        if (FindSenderSession() is not { } session)
        {
            return;
        }

        WelcomePartner(session);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveEnd()
    {
        if (FindSenderSession() is null)
        {
            return;
        }

        Abandon();
        _room.Notify(Localize("O outro jogador encerrou a troca."));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveOffer(string serializedOffer)
    {
        if (FindSenderSession() is not { IsSettling: false } session)
        {
            return;
        }

        session.ReplacePartnerOffer(_offerSerializer.Deserialize(serializedOffer));
        _room.Notify(Localize("Confira os itens antes de confirmar."));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveConfirmation(string agreement)
    {
        if (FindSenderSession() is not { IsSettling: false } session)
        {
            return;
        }

        session.ConfirmPartner(agreement);
        _room.Notify(Localize("O outro jogador confirmou."));
        SettleWhenAgreed(session);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveSettlement(string agreement)
    {
        if (GameSession.IsOnline || FindSenderSession() is not { IsSettling: false } session)
        {
            RpcId(SenderId, MethodName.ReceiveSettlementResult, false);
            return;
        }

        session.ConfirmPartner(agreement);
        var isSettled = TryAcceptSettlement(session);
        RpcId(SenderId, MethodName.ReceiveSettlementResult, isSettled);
        Finish(session, isSettled);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveSettlementResult(bool isSettled)
    {
        if (GameSession.IsOnline || FindSenderSession() is not { IsSettling: true } session)
        {
            return;
        }

        _character.ReceiveTradedItems(isSettled ? session.PartnerOffer : session.OwnOffer);
        _saveCharacter();
        Finish(session, isSettled);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveServerSettlement(string tradeIdText, string agreement)
    {
        if (!GameSession.IsOnline
            || FindSenderSession() is not { IsSettling: false } session
            || !Guid.TryParse(tradeIdText, out var tradeId))
        {
            return;
        }

        session.ConfirmPartner(agreement);
        if (!session.IsAgreed)
        {
            RpcId(SenderId, MethodName.ReceiveServerRefusal);
            Finish(session, false);
            return;
        }

        session.BeginSettlement();
        SettleOnServer(session, tradeId);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveServerRefusal()
    {
        if (FindSenderSession() is { IsSettling: true } session)
        {
            session.HasPartnerRefused = true;
        }
    }

    private async void SettleOnServer(TradeSession session, Guid tradeId)
    {
        var outcome = await _actions.RunAsync(new OfferTrade(
            tradeId,
            session.OwnOffer.Select(item => item.Id).ToList(),
            session.PartnerOffer.Select(ItemFingerprint.Create).ToList()));
        for (var check = 0; outcome.IsWaitingForPartner; check++)
        {
            await ToSignal(GetTree().CreateTimer(PartnerCheckSeconds), SceneTreeTimer.SignalName.Timeout);
            var isGivingUp = session.HasPartnerRefused || check >= MaximumPartnerChecks;
            outcome = await _actions.RunAsync(isGivingUp ? new CancelTrade(tradeId) : new CheckTrade(tradeId));
        }

        var isSettled = outcome.IsCompleted && outcome.FailureReason.Length == 0;
        if (!outcome.IsCompleted && Session == session && _room.MemberNames.ContainsKey(session.PartnerId))
        {
            RpcId(session.PartnerId, MethodName.ReceiveServerRefusal);
        }

        Finish(session, isSettled);
    }

    private TradeSession? FindSenderSession() => Session?.PartnerId == SenderId ? Session : null;

    private void WelcomePartner(TradeSession session)
    {
        session.IsPartnerPresent = true;
        SendOffer(session);
    }

    private void SendOffer(TradeSession session)
    {
        if (session.IsPartnerPresent)
        {
            RpcId(session.PartnerId, MethodName.ReceiveOffer, _offerSerializer.Serialize(session.OwnOffer));
        }

        _room.Notify(Localize("Clique nos itens da mochila para oferecer ou retirar."));
    }

    private void SettleWhenAgreed(TradeSession session)
    {
        var isCoordinator = Multiplayer.GetUniqueId() < session.PartnerId;
        if (!isCoordinator || !session.IsAgreed)
        {
            return;
        }

        session.BeginSettlement();
        if (GameSession.IsOnline)
        {
            var tradeId = Guid.NewGuid();
            RpcId(session.PartnerId, MethodName.ReceiveServerSettlement, tradeId.ToString(), session.DescribeOwnAgreement());
            SettleOnServer(session, tradeId);
            return;
        }

        _character.TryExchange(session.OwnOffer, []);
        RpcId(session.PartnerId, MethodName.ReceiveSettlement, session.DescribeOwnAgreement());
    }

    private bool TryAcceptSettlement(TradeSession session)
    {
        if (!session.IsAgreed)
        {
            return false;
        }

        session.BeginSettlement();
        if (!_character.TryExchange(session.OwnOffer, session.PartnerOffer))
        {
            return false;
        }

        _saveCharacter();
        return true;
    }

    private void Finish(TradeSession session, bool isSettled)
    {
        session.Clear();
        _room.Notify(isSettled ? Localize("Troca concluída!") : Localize("A troca não foi feita. Confira os itens e o espaço na mochila."));
    }

    private void WithdrawMissingItems()
    {
        if (Session is not { IsSettling: false } session || !session.RemoveMissing(_character.Inventory))
        {
            return;
        }

        SendOffer(session);
    }

    private void HandleMemberDeparture(int memberId)
    {
        if (Session?.PartnerId != memberId)
        {
            return;
        }

        Abandon();
    }

    private void Abandon()
    {
        if (Session is not { } session)
        {
            return;
        }

        Session = null;
        if (!session.IsSettling || GameSession.IsOnline)
        {
            return;
        }

        _character.ReceiveTradedItems(session.OwnOffer);
        _saveCharacter();
    }
}
