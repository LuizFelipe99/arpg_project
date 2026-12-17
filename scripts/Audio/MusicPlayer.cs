using Godot;

namespace ArpgBase.Audio;

public partial class MusicPlayer : Node
{
    private const float SilentVolumeDb = -60f;

    private readonly Dictionary<string, MusicTrackDefinition> _tracksById = [];
    private readonly AudioStreamPlayer[] _decks = [new(), new()];

    private float _crossfadeSeconds;
    private int _activeDeckIndex;
    private string? _currentTrackId;
    private Tween? _crossfade;

    public void Initialize(AudioRules rules)
    {
        AudioBuses.EnsureCreated(rules.EffectsLimiterCeilingDb);
        _crossfadeSeconds = rules.MusicCrossfadeSeconds;
        foreach (var track in rules.Music)
        {
            _tracksById[track.Id] = track;
        }

        foreach (var deck in _decks)
        {
            deck.Bus = AudioBuses.MusicBusName;
            deck.VolumeDb = SilentVolumeDb;
            AddChild(deck);
        }
    }

    public void Play(string trackId)
    {
        if (trackId == _currentTrackId || !_tracksById.TryGetValue(trackId, out var track))
        {
            return;
        }

        _currentTrackId = trackId;
        var fadingDeck = _decks[_activeDeckIndex];
        _activeDeckIndex = 1 - _activeDeckIndex;
        var risingDeck = _decks[_activeDeckIndex];
        risingDeck.Stream = LoadLooping(track.Path);
        risingDeck.VolumeDb = SilentVolumeDb;
        risingDeck.Play();
        Crossfade(fadingDeck, risingDeck, track.VolumeDb);
    }

    private static AudioStream LoadLooping(string path)
    {
        var stream = GD.Load<AudioStream>(path);
        if (stream is AudioStreamOggVorbis oggStream)
        {
            oggStream.Loop = true;
        }

        return stream;
    }

    private void Crossfade(AudioStreamPlayer fadingDeck, AudioStreamPlayer risingDeck, float targetVolumeDb)
    {
        _crossfade?.Kill();
        _crossfade = CreateTween().SetParallel();
        _crossfade.TweenProperty(risingDeck, "volume_db", targetVolumeDb, _crossfadeSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _crossfade.TweenProperty(fadingDeck, "volume_db", SilentVolumeDb, _crossfadeSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.In);
        _crossfade.Chain().TweenCallback(Callable.From(fadingDeck.Stop));
    }
}
