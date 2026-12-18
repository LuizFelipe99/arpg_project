using Godot;

namespace ArpgBase.Audio;

public static class AudioBuses
{
    public const string MusicBusName = "Music";
    public const string EffectsBusName = "Effects";

    private const string MasterBusName = "Master";
    private const float DefaultLimiterCeilingDb = -1.5f;

    public static void EnsureCreated(float limiterCeilingDb = DefaultLimiterCeilingDb)
    {
        EnsureBus(MusicBusName);
        var effectsBusIndex = EnsureBus(EffectsBusName);
        if (AudioServer.GetBusEffectCount(effectsBusIndex) > 0)
        {
            return;
        }

        AudioServer.AddBusEffect(effectsBusIndex, new AudioEffectCompressor
        {
            Threshold = -14f,
            Ratio = 4f,
            AttackUs = 2000f,
            ReleaseMs = 150f
        });
        AudioServer.AddBusEffect(effectsBusIndex, new AudioEffectHardLimiter { CeilingDb = limiterCeilingDb });
        AudioServer.AddBusEffect(
            AudioServer.GetBusIndex(MasterBusName), new AudioEffectHardLimiter { CeilingDb = limiterCeilingDb });
    }

    public static void SetVolume(AudioChannel channel, float linearVolume)
    {
        EnsureCreated();
        AudioServer.SetBusVolumeLinear(AudioServer.GetBusIndex(GetBusName(channel)), linearVolume);
    }

    private static string GetBusName(AudioChannel channel)
    {
        return channel switch
        {
            AudioChannel.Music => MusicBusName,
            AudioChannel.Effects => EffectsBusName,
            _ => MasterBusName
        };
    }

    private static int EnsureBus(string busName)
    {
        var existingIndex = AudioServer.GetBusIndex(busName);
        if (existingIndex >= 0)
        {
            return existingIndex;
        }

        AudioServer.AddBus();
        var createdIndex = AudioServer.BusCount - 1;
        AudioServer.SetBusName(createdIndex, busName);
        AudioServer.SetBusSend(createdIndex, MasterBusName);
        return createdIndex;
    }
}
