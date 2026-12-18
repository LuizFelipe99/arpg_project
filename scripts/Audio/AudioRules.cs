namespace ArpgBase.Audio;

public sealed record SoundEffectDefinition(
    string Id,
    IReadOnlyList<string> Paths,
    float VolumeDb,
    int MaximumVoices,
    float MinimumIntervalSeconds,
    float RandomPitch);

public sealed record MusicTrackDefinition(string Id, string Path, float VolumeDb);

public sealed record AudioRules(
    float MusicCrossfadeSeconds,
    float EffectsLimiterCeilingDb,
    IReadOnlyList<MusicTrackDefinition> Music,
    IReadOnlyList<SoundEffectDefinition> Effects);
