using ArpgBase.Persistence;

namespace ArpgBase.Authority;

public sealed record ReceivedChanges
{
    public IReadOnlyDictionary<Guid, CharacterSave> Characters { get; init; } = new Dictionary<Guid, CharacterSave>();
    public IReadOnlyCollection<Guid> ArchivedCharacterIds { get; init; } = [];
    public StashSave? Stash { get; init; }
    public CurrencyStashSave? Currencies { get; init; }
    public WalletSave? Wallet { get; init; }

    public bool IsComplete => Characters.Values.All(IsFilled)
        && (Stash is null || Stash.Tabs?.All(tab => tab?.Items is not null) == true)
        && (Currencies is null || Currencies.Counts is not null);

    private static bool IsFilled(CharacterSave save)
    {
        return save is
        {
            Inventory: not null,
            Equipment: not null,
            ReserveWeaponSet: not null,
            Essences: not null,
            Gems: not null,
            BossFragments: not null,
            TormentKeys: not null,
            Potions: not null,
            OwnedEffectPotionIds: not null,
            EffectPotionSlots: not null,
            EffectPotionCharges: not null,
            SkillRanks: not null,
            AugmentRanks: not null,
            SkillSlots: not null,
            AttributePoints: not null,
            ClearedDifficultyIds: not null,
            UnlockedZoneIds: not null,
            UnlockedMapMechanicIds: not null,
            DefeatedRiftBossIds: not null
        } && (save.Builds ?? []).All(build => build is
        {
            SkillRanks: not null,
            AugmentRanks: not null,
            AttributePoints: not null,
            SkillSlots: not null
        });
    }
}
