using ArpgBase.Actions;

namespace ArpgBase.Accounts;

public interface ILiveAccount
{
    Guid CharacterId { get; }

    void SaveEverything();

    void Apply(AccountChange change);
}
