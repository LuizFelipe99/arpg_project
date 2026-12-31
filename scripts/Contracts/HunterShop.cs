using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using ArpgBase.Rifts;

namespace ArpgBase.Contracts;

public sealed class HunterShop(GameCatalog catalog, Character character, AccountWallet wallet, LootGenerator lootGenerator)
{
    private const float CrateRarityBonus = 0.5f;

    public string DescribeOffer(HunterOffer offer)
    {
        return offer.Kind switch
        {
            HunterOfferKind.Essence => $"{catalog.GetEssence(offer.EssenceId!).Name} ×{offer.Amount}",
            HunterOfferKind.Crate => Localize("Baú do Caçador: um item de chefe do tipo escolhido"),
            HunterOfferKind.TormentKey => Localize("Chave do Tormento do chefe escolhido"),
            _ => offer.Id
        };
    }

    public string? FindRejection(HunterOffer offer)
    {
        if (wallet.HunterMarks < offer.Price)
        {
            return Localize($"Faltam {offer.Price - wallet.HunterMarks} Marcas do Caçador.");
        }

        return offer.Kind switch
        {
            HunterOfferKind.Essence when character.CountCurrencyRoom(offer.EssenceId!) < offer.Amount =>
                Localize("Você já carrega o máximo desta essência."),
            HunterOfferKind.Crate when character.IsInventoryFull => Localize("Libere um espaço na mochila."),
            HunterOfferKind.TormentKey when !character.World.HasReachedTorment =>
                Localize($"As chaves só servem a partir da Fenda nível {catalog.Torment.MinimumRiftLevel}."),
            _ => null
        };
    }

    public string? FindRejection(HunterOffer offer, HunterChoice choice)
    {
        var hasNoKeyRoom = offer.Kind == HunterOfferKind.TormentKey
            && character.TormentKeys.CountRoom(TormentRules.FindKeyId(choice.BossId)) < offer.Amount;
        return hasNoKeyRoom ? Localize("Você já carrega o máximo desta chave.") : FindRejection(offer);
    }

    public ItemInstance? Buy(HunterOffer offer, HunterChoice choice)
    {
        if (FindRejection(offer, choice) is not null || !wallet.TrySpendHunterMarks(offer.Price))
        {
            return null;
        }

        return offer.Kind switch
        {
            HunterOfferKind.Crate => DeliverCrate(choice.Slot),
            HunterOfferKind.TormentKey => DeliverTormentKey(choice.BossId, offer.Amount),
            _ => DeliverEssence(offer)
        };
    }

    private ItemInstance? DeliverTormentKey(string bossId, int amount)
    {
        character.TormentKeys.TryAdd(TormentRules.FindKeyId(bossId), amount);
        return null;
    }

    private ItemInstance? DeliverEssence(HunterOffer offer)
    {
        character.Essences.TryAdd(offer.EssenceId!, offer.Amount);
        return null;
    }

    private ItemInstance DeliverCrate(EquipmentSlot slot)
    {
        var item = lootGenerator.GenerateForSlot(
            character.Level, LootQuality.Boss, CrateRarityBonus, slot, character.Suits);
        character.TryCollect(item);
        return item;
    }
}
