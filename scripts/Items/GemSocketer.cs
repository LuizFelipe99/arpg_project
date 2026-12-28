using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class GemSocketer(GameCatalog catalog)
{
    public StatRoll CalculateRoll(ItemInstance item, GemDefinition gem)
    {
        var range = gem.Range;
        return new StatRoll(range.Stat, StatScaling.ScaleWithItemLevel(range, item.ItemLevel, range.Maximum));
    }

    public string? FindSocketRejection(ItemInstance item)
    {
        if (item.IsUnidentified)
        {
            return ItemInstance.UnidentifiedRejection;
        }

        if (item.SocketCount == 0)
        {
            return Localize("Este item não tem encaixes. A Essência da Abertura cria um.");
        }

        return item.FreeSocketCount == 0 ? Localize("Todos os encaixes deste item já têm gema.") : null;
    }

    public ItemInstance? Socket(ItemInstance item, GemDefinition gem)
    {
        if (FindSocketRejection(item) is not null)
        {
            return null;
        }

        return item with { Gems = [.. item.SocketedGems, new SocketedGem(gem.Id, CalculateRoll(item, gem))] };
    }

    public ItemInstance RemoveGems(ItemInstance item) => item with { Gems = [] };

    public GemDefinition? FindUpgrade(GemDefinition gem)
    {
        return gem.CanUpgrade ? catalog.FindGem(GemDefinition.CreateId(gem.Type.Id, gem.QualityIndex + 1)) : null;
    }
}
