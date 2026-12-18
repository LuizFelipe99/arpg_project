import numpy as np
from scipy import signal

SAMPLE_RATE = 44100
rng = np.random.default_rng(1977)


def time_axis(duration):
    return np.arange(int(duration * SAMPLE_RATE)) / SAMPLE_RATE


def silence(duration):
    return np.zeros(int(duration * SAMPLE_RATE))


def note_frequency(midi_note):
    return 440.0 * 2.0 ** ((midi_note - 69) / 12.0)


def white_noise(duration):
    return rng.uniform(-1.0, 1.0, int(duration * SAMPLE_RATE))


def exponential_decay(duration, decay_seconds):
    return np.exp(-time_axis(duration) / decay_seconds)


def attack_release(duration, attack_seconds, release_seconds):
    samples = int(duration * SAMPLE_RATE)
    envelope = np.ones(samples)
    attack_samples = min(samples, max(1, int(attack_seconds * SAMPLE_RATE)))
    release_samples = min(samples - attack_samples, max(1, int(release_seconds * SAMPLE_RATE)))
    envelope[:attack_samples] = np.linspace(0.0, 1.0, attack_samples)
    if release_samples > 0:
        envelope[samples - release_samples:] *= np.linspace(1.0, 0.0, release_samples)
    return envelope


def lowpass(sound, cutoff, order=2):
    sections = signal.butter(order, min(cutoff, SAMPLE_RATE * 0.45), "low", fs=SAMPLE_RATE, output="sos")
    return signal.sosfilt(sections, sound)


def highpass(sound, cutoff, order=2):
    sections = signal.butter(order, cutoff, "high", fs=SAMPLE_RATE, output="sos")
    return signal.sosfilt(sections, sound)


def bandpass(sound, low, high, order=2):
    sections = signal.butter(order, [low, min(high, SAMPLE_RATE * 0.45)], "band", fs=SAMPLE_RATE, output="sos")
    return signal.sosfilt(sections, sound)


def sweep_bandpass(sound, start_frequency, end_frequency, band_ratio=0.5, step_count=24):
    output = np.zeros_like(sound)
    positions = np.linspace(0.0, 1.0, len(sound))
    centers = np.geomspace(start_frequency, end_frequency, step_count)
    for step_index, center in enumerate(centers):
        weight = np.clip(1.0 - np.abs(positions * (step_count - 1) - step_index), 0.0, 1.0)
        output += bandpass(sound, center * (1.0 - band_ratio / 2.0), center * (1.0 + band_ratio / 2.0)) * weight
    return output


def sine(frequency, duration, phase=0.0):
    return np.sin(2.0 * np.pi * frequency * time_axis(duration) + phase)


def gliding_sine(start_frequency, end_frequency, duration, curve=1.0):
    progress = np.linspace(0.0, 1.0, int(duration * SAMPLE_RATE)) ** curve
    frequencies = start_frequency * (end_frequency / start_frequency) ** progress
    return np.sin(2.0 * np.pi * np.cumsum(frequencies) / SAMPLE_RATE)


def sawtooth(frequency, duration, detune_cents=0.0):
    detuned = frequency * 2.0 ** (detune_cents / 1200.0)
    return signal.sawtooth(2.0 * np.pi * detuned * time_axis(duration) + rng.uniform(0, 2 * np.pi))


def bell(frequency, duration, decay_seconds=1.2, brightness=1.0):
    partials = [(1.0, 1.0, 1.0), (2.0, 0.5, 0.7), (2.76, 0.4 * brightness, 0.5), (5.4, 0.25 * brightness, 0.3),
                (8.93, 0.12 * brightness, 0.18)]
    output = silence(duration)
    for ratio, amplitude, decay_ratio in partials:
        output += sine(frequency * ratio, duration) * amplitude * exponential_decay(duration, decay_seconds * decay_ratio)
    return output * attack_release(duration, 0.003, 0.05)


def pluck(frequency, duration, decay_seconds=0.8, harmonic_count=10, brightness=0.6):
    output = silence(duration)
    for harmonic in range(1, harmonic_count + 1):
        partial_frequency = frequency * harmonic
        if partial_frequency > SAMPLE_RATE * 0.4:
            break
        amplitude = brightness ** (harmonic - 1) / harmonic ** 0.5
        output += sine(partial_frequency, duration, rng.uniform(0, 2 * np.pi)) * amplitude * exponential_decay(
            duration, decay_seconds / harmonic ** 0.7)
    return output * attack_release(duration, 0.002, 0.03)


def soft_pad(frequencies, duration, cutoff=1800.0, attack_seconds=1.2, release_seconds=1.5):
    output = silence(duration)
    for frequency in frequencies:
        for detune in (-7.0, 0.0, 7.0):
            output += sawtooth(frequency, duration, detune)
    output = lowpass(output / (len(frequencies) * 3), cutoff, 2)
    return output * attack_release(duration, attack_seconds, release_seconds)


def flute(frequency, duration, vibrato_depth=0.004):
    times = time_axis(duration)
    vibrato = 1.0 + vibrato_depth * np.sin(2 * np.pi * 5.2 * times) * np.clip(times / 0.3, 0, 1)
    phase = 2 * np.pi * np.cumsum(frequency * vibrato) / SAMPLE_RATE
    tone = np.sin(phase) + 0.25 * np.sin(2 * phase) + 0.08 * np.sin(3 * phase)
    breath = lowpass(white_noise(duration), frequency * 3) * 0.04
    return (tone + breath) * attack_release(duration, 0.08, min(0.25, duration * 0.4))


def kick(duration=0.45, punch=1.0):
    body = gliding_sine(150 * punch, 45, duration, 0.35) * exponential_decay(duration, 0.16)
    click = highpass(white_noise(duration), 2000) * exponential_decay(duration, 0.006) * 0.25
    return body + click


def snare(duration=0.3):
    tone = sine(190, duration) * exponential_decay(duration, 0.05) * 0.5
    rattle = bandpass(white_noise(duration), 1500, 7000) * exponential_decay(duration, 0.09)
    return tone + rattle


def tom(frequency, duration=0.5):
    return gliding_sine(frequency * 1.4, frequency, duration, 0.3) * exponential_decay(duration, 0.2)


def hat(duration=0.08):
    return highpass(white_noise(duration), 7000, 4) * exponential_decay(duration, 0.02)


def frame_drum(duration=0.5):
    return (gliding_sine(110, 70, duration, 0.4) * exponential_decay(duration, 0.14)
            + bandpass(white_noise(duration), 200, 900) * exponential_decay(duration, 0.05) * 0.4)


def reverb_impulse(decay_seconds, duration, damping=5000.0):
    left = lowpass(white_noise(duration), damping) * exponential_decay(duration, decay_seconds / 6.9)
    right = lowpass(white_noise(duration), damping) * exponential_decay(duration, decay_seconds / 6.9)
    return left, right


def add_reverb(mono_or_stereo, mix=0.25, decay_seconds=1.8, damping=5000.0):
    stereo = to_stereo(mono_or_stereo)
    impulse_left, impulse_right = reverb_impulse(decay_seconds, decay_seconds * 1.2, damping)
    impulse_left /= np.sqrt(np.sum(impulse_left ** 2))
    impulse_right /= np.sqrt(np.sum(impulse_right ** 2))
    wet_left = signal.fftconvolve(stereo[:, 0], impulse_left)[: len(stereo)]
    wet_right = signal.fftconvolve(stereo[:, 1], impulse_right)[: len(stereo)]
    wet = np.stack([wet_left, wet_right], axis=1)
    return stereo * (1.0 - mix) + wet * mix


def to_stereo(sound, pan=0.0):
    if sound.ndim == 2:
        return sound
    left_gain = np.cos((pan + 1.0) * np.pi / 4.0)
    right_gain = np.sin((pan + 1.0) * np.pi / 4.0)
    return np.stack([sound * left_gain, sound * right_gain], axis=1) * np.sqrt(2.0)


def pad_tail(sound, tail_seconds):
    tail = np.zeros((int(tail_seconds * SAMPLE_RATE),) + sound.shape[1:])
    return np.concatenate([sound, tail])


def normalize(sound, peak=0.9):
    maximum = np.max(np.abs(sound))
    return sound if maximum == 0 else sound / maximum * peak


def soft_clip(sound, drive=1.2):
    return np.tanh(sound * drive) / np.tanh(drive)


def fade_edges(sound, fade_in_seconds=0.002, fade_out_seconds=0.02):
    samples = len(sound)
    envelope = np.ones(samples)
    fade_in = min(samples, int(fade_in_seconds * SAMPLE_RATE))
    fade_out = min(samples, int(fade_out_seconds * SAMPLE_RATE))
    envelope[:fade_in] = np.linspace(0, 1, fade_in)
    envelope[samples - fade_out:] *= np.linspace(1, 0, fade_out)
    return sound * (envelope[:, None] if sound.ndim == 2 else envelope)
