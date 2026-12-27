using ArpgBase.Items;

namespace ArpgBase.Players;

public sealed record PlayerLook(
    CharacterClass Class,
    int Level,
    SkinDefinition Skin,
    ItemDefinition? Weapon,
    ItemDefinition? Shield,
    AuraDefinition Aura,
    TitleDefinition Title);
