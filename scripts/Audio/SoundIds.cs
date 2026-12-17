using ArpgBase.Combat;
using ArpgBase.World;

namespace ArpgBase.Audio;

public static class SoundIds
{
    public const string AttackSwing = "attack_swing";
    public const string AttackBow = "attack_bow";
    public const string AttackMagic = "attack_magic";
    public const string Hit = "hit";
    public const string CriticalHit = "hit_critical";
    public const string EnemyDeath = "enemy_death";
    public const string PlayerHurt = "player_hurt";
    public const string ItemDrop = "drop_item";
    public const string Potion = "potion";
    public const string LevelUp = "level_up";

    public static string ForSpell(Element element) => $"spell_{element.ToString().ToLowerInvariant()}";

    public static string ForDrop(string rarityId) => $"drop_{rarityId}";

    public static string ForZone(ZoneKind kind) => kind.ToString().ToLowerInvariant();
}
