namespace ArpgBase.Contracts;

public sealed record WeeklyContract(
    string Id,
    ContractKind Kind,
    int Marks,
    int Amount,
    string? Option,
    int RequiredProgress,
    string Description);
