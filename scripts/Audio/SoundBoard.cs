using Godot;

namespace ArpgBase.Audio;

public partial class SoundBoard : Node
{
    private readonly Dictionary<string, AudioStreamPlayer> _playersBySoundId = [];
    private readonly Dictionary<string, float> _minimumIntervalsBySoundId = [];
    private readonly Dictionary<string, ulong> _lastPlayedMillisecondsBySoundId = [];

    public void Initialize(AudioRules rules)
    {
        AudioBuses.EnsureCreated(rules.EffectsLimiterCeilingDb);
        foreach (var effect in rules.Effects)
        {
            AddEffect(effect);
        }
    }

    public void Play(string soundId)
    {
        if (!_playersBySoundId.TryGetValue(soundId, out var player) || IsTooSoon(soundId))
        {
            return;
        }

        _lastPlayedMillisecondsBySoundId[soundId] = Time.GetTicksMsec();
        player.Play();
    }

    public void PlayFirstAvailable(params string[] soundIds)
    {
        var availableSoundId = soundIds.FirstOrDefault(_playersBySoundId.ContainsKey);
        if (availableSoundId is null)
        {
            return;
        }

        Play(availableSoundId);
    }

    private bool IsTooSoon(string soundId)
    {
        if (!_lastPlayedMillisecondsBySoundId.TryGetValue(soundId, out var lastPlayedMilliseconds))
        {
            return false;
        }

        var elapsedSeconds = (Time.GetTicksMsec() - lastPlayedMilliseconds) / 1000f;
        return elapsedSeconds < _minimumIntervalsBySoundId[soundId];
    }

    private void AddEffect(SoundEffectDefinition effect)
    {
        var randomizer = new AudioStreamRandomizer
        {
            RandomPitch = Mathf.Max(1f, effect.RandomPitch),
            PlaybackMode = AudioStreamRandomizer.PlaybackModeEnum.RandomNoRepeats
        };
        foreach (var path in effect.Paths)
        {
            randomizer.AddStream(-1, GD.Load<AudioStream>(path));
        }

        var player = new AudioStreamPlayer
        {
            Name = $"Sound_{effect.Id}",
            Stream = randomizer,
            VolumeDb = effect.VolumeDb,
            MaxPolyphony = Mathf.Max(1, effect.MaximumVoices),
            Bus = AudioBuses.EffectsBusName
        };
        AddChild(player);
        _playersBySoundId[effect.Id] = player;
        _minimumIntervalsBySoundId[effect.Id] = effect.MinimumIntervalSeconds;
    }
}
