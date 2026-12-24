using ArpgBase.Actions;

namespace ArpgBase.Authority;

public sealed record ActionResult(
    AccountState State, ActionOutcome Outcome, AccountChange? Change = null, string? PaceWarning = null);
