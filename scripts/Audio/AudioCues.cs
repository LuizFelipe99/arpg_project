using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.World;

namespace ArpgBase.Audio;

public sealed class AudioCues(SoundBoard soundBoard, MusicPlayer musicPlayer)
{
    public void Connect(Player player, LootSpawner lootSpawner, ZoneNavigator navigator)
    {
        player.Character.LeveledUp += () => soundBoard.Play(SoundIds.LevelUp);
        player.Character.ParagonLeveledUp += () => soundBoard.Play(SoundIds.LevelUp);
        player.PotionDrunk += () => soundBoard.Play(SoundIds.Potion);
        lootSpawner.ItemDropped += PlayDrop;
        navigator.ZoneEntered += PlayZoneMusic;
    }

    private void PlayDrop(ItemInstance item, bool isRevealed)
    {
        if (!isRevealed)
        {
            return;
        }

        soundBoard.PlayFirstAvailable(SoundIds.ForDrop(item.RarityId), SoundIds.ItemDrop);
    }

    private void PlayZoneMusic(Zone zone)
    {
        musicPlayer.Play(SoundIds.ForZone(zone.Definition.Kind));
    }
}
