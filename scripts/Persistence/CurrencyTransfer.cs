namespace ArpgBase.Persistence;

public sealed record CurrencyTransfer(Guid Id, Guid CharacterId, string EssenceId, int CharacterChange);
