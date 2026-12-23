using ArpgBase.Actions;

namespace ArpgBase.Accounts;

public sealed record PendingLoot(Guid CharacterId, LootSource Source, Action<LootBundle> Deliver, ILiveAccount? Owner);

public sealed record PendingRequest(ILiveAccount? Owner, Guid? CharacterId, GameAction? Action, Action<ActionOutcome> Complete)
{
    public ActionRequest? Request { get; init; }
    public bool IsRequestedByPlayer => Action is not null and not CollectLoot;
}
