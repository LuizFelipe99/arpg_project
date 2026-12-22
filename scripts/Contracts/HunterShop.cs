using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Contracts;

public sealed class HunterShop(GameCatalog catalog, Character character, AccountWallet wallet, LootGenerator lootGenerator)
{
    private const float CrateRarityBonus = 0.5f;

    public string DescribeOffer(HunterOffer offer)
    {
        return offer.Kind switch
        {
            HunterOfferKind.Essence => $"{catalog.GetEssence(offer.EssenceId!).Name} ×{offer.Amount}",
            HunterOfferKind.Crate => "Baú do Caçador: um item de chefe do tipo escolhido",
            _ => offer.Id
        };
    }

    public string? FindRejection(HunterOffer offer)
    {
        if (wallet.HunterMarks < offer.Price)
        {
            return $"Faltam {offer.Price - wallet.HunterMarks} Marcas do Caçador.";
        }

        return offer.Kind switch
        {
            HunterOfferKind.Essence when character.CountCurrencyRoom(offer.EssenceId!) < offer.Amount =>
                "Não cabe na mochila.",
            HunterOfferKind.Crate when character.IsInventoryFull => "Libere um espaço na mochila.",
            _ => null
        };
    }

    public ItemInstance? Buy(HunterOffer offer, EquipmentSlot slot)
    {
        if (FindRejection(offer) is not null || !wallet.TrySpendHunterMarks(offer.Price))
        {
            return null;
        }

        return offer.Kind == HunterOfferKind.Crate ? DeliverCrate(slot) : DeliverEssence(offer);
    }

    private ItemInstance? DeliverEssence(HunterOffer offer)
    {
        character.Essences.TryAdd(offer.EssenceId!, offer.Amount);
        return null;
    }

    private ItemInstance DeliverCrate(EquipmentSlot slot)
    {
        var item = lootGenerator.GenerateForSlot(
            character.Level, LootQuality.Boss, CrateRarityBonus, slot, character.CanUse);
        character.TryCollect(item);
        return item;
    }
}
