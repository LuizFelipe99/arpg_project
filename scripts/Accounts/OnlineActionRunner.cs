using ArpgBase.Actions;
using ArpgBase.Items;
using ArpgBase.Players;

namespace ArpgBase.Accounts;

public sealed class OnlineActionRunner(OnlineLink link, Guid characterId, Character character, Merchant merchant)
    : IActionRunner
{
    public bool IsBusy => link.IsBusy;

    public async Task<ActionOutcome> RunAsync(GameAction action)
    {
        var outcome = await link.RunAsync(characterId, action);
        if (outcome.Merchant is { } merchantSave)
        {
            merchant.Load(merchantSave);
        }

        var carriedItem = character.Inventory.FirstOrDefault(item => item.Id == outcome.Item?.Id);
        return carriedItem is null ? outcome : outcome with { Item = carriedItem };
    }

    public void Collect(LootSource source, Action<LootBundle> deliver)
    {
        link.Collect(characterId, source, deliver);
    }
}
