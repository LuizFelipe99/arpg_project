import numpy as np

from synthesis import (add_reverb, attack_release, bandpass, bell, exponential_decay, fade_edges, flute, gliding_sine,
                       highpass, lowpass, note_frequency, normalize, pad_tail, pluck, rng, silence, sine,
                       sweep_bandpass, time_axis, white_noise)


def finish(sound, reverb_mix=0.12, reverb_seconds=0.8, peak=0.9, tail_seconds=0.0):
    sound = pad_tail(sound, tail_seconds) if tail_seconds > 0 else sound
    return normalize(fade_edges(add_reverb(sound, reverb_mix, reverb_seconds)), peak)


def whoosh(duration, start_frequency, end_frequency, band_ratio=0.8):
    body = sweep_bandpass(white_noise(duration), start_frequency, end_frequency, band_ratio)
    return body * np.sin(np.linspace(0, np.pi, len(body))) ** 1.5


def attack_swing(variant):
    duration = 0.22 + variant * 0.03
    sound = whoosh(duration, 500 + variant * 120, 2600 - variant * 300)
    return finish(sound, 0.05, 0.4, 0.8)


def attack_bow(variant):
    duration = 0.35
    string = pluck(note_frequency(50 + variant * 2), duration, 0.12, 8, 0.5) * 0.7
    release = whoosh(duration, 2400, 900, 0.6) * 0.5
    return finish(string + release, 0.06, 0.5, 0.75)


def attack_magic(variant):
    duration = 0.28
    chirp = gliding_sine(note_frequency(76 + variant * 3), note_frequency(64 + variant * 3), duration, 0.6)
    shimmer = sine(note_frequency(88 + variant * 3), duration) * 0.15
    body = (chirp + shimmer) * exponential_decay(duration, 0.09) * attack_release(duration, 0.004, 0.05)
    air = whoosh(duration, 3000, 1200, 0.5) * 0.25
    return finish(body + air, 0.15, 0.7, 0.7)


def hit(variant):
    duration = 0.16
    thump = gliding_sine(170 - variant * 18, 70, duration, 0.4) * exponential_decay(duration, 0.045)
    crack = bandpass(white_noise(duration), 900 + variant * 250, 4000) * exponential_decay(duration, 0.012) * 0.6
    return finish(thump + crack, 0.04, 0.3, 0.85)


def hit_critical(variant):
    duration = 0.38
    thump = gliding_sine(210, 55, duration, 0.4) * exponential_decay(duration, 0.07)
    crack = bandpass(white_noise(duration), 1200, 6000) * exponential_decay(duration, 0.02) * 0.7
    ring = (sine(note_frequency(81 + variant), duration) + 0.5 * sine(note_frequency(88 + variant), duration))
    ring *= exponential_decay(duration, 0.12) * 0.18
    return finish(thump + crack + ring, 0.1, 0.6, 0.9)


def enemy_death(variant):
    duration = 0.5
    groan = lowpass(white_noise(duration), 700) * exponential_decay(duration, 0.16)
    drop = gliding_sine(140 - variant * 15, 40, duration, 0.5) * exponential_decay(duration, 0.12) * 0.7
    return finish(groan + drop, 0.12, 0.7, 0.7)


def player_hurt(variant):
    duration = 0.22
    thud = gliding_sine(120 + variant * 10, 60, duration, 0.4) * exponential_decay(duration, 0.06)
    grit = bandpass(white_noise(duration), 400, 1800) * exponential_decay(duration, 0.03) * 0.5
    return finish(thud + grit, 0.05, 0.4, 0.8)


def spell_fire(variant):
    duration = 0.75
    roar = sweep_bandpass(white_noise(duration), 300, 1600, 1.0) * attack_release(duration, 0.03, 0.4)
    rumble = lowpass(white_noise(duration), 180) * attack_release(duration, 0.02, 0.5) * 1.6
    crackle_points = rng.random(len(roar)) < 0.0025
    crackles = highpass(crackle_points * rng.uniform(-1, 1, len(roar)), 2500) * 2.5
    crackles *= np.linspace(1, 0.2, len(roar))
    return finish(roar + rumble + crackles, 0.18, 0.9, 0.85)


def spell_ice(variant):
    duration = 0.9
    shards = silence(duration)
    for index, semitone in enumerate([0, 7, 12, 19, 24]):
        start = int(index * 0.025 * 44100)
        tone = bell(note_frequency(84 + semitone + variant), duration - index * 0.025, 0.35, 1.3) * 0.35
        shards[start:start + len(tone)] += tone
    frost = highpass(white_noise(duration), 5000) * exponential_decay(duration, 0.18) * 0.35
    return finish(shards + frost, 0.3, 1.2, 0.8)


def spell_lightning(variant):
    duration = 0.55
    times = time_axis(duration)
    crackle = highpass(white_noise(duration), 1200) * (rng.random(len(times)) < 0.35)
    gate = (np.sin(2 * np.pi * (38 + variant * 7) * times) > -0.2).astype(float)
    zap = gliding_sine(1400, 180, duration, 0.4) * 0.35
    body = (crackle * gate + zap) * exponential_decay(duration, 0.14)
    thunder = lowpass(white_noise(duration), 220) * exponential_decay(duration, 0.2) * 1.4
    return finish(body + thunder, 0.15, 0.9, 0.85)


def spell_arcane(variant):
    duration = 0.8
    chord = silence(duration)
    for semitone in (0, 4, 7, 11):
        frequency = note_frequency(72 + semitone + variant)
        times = time_axis(duration)
        chord += np.sin(2 * np.pi * frequency * times + 0.4 * np.sin(2 * np.pi * 6 * times)) * 0.25
    chord *= attack_release(duration, 0.03, 0.5) * exponential_decay(duration, 0.35)
    sparkle = sweep_bandpass(white_noise(duration), 6000, 2500, 0.4) * attack_release(duration, 0.01, 0.6) * 0.3
    return finish(chord + sparkle, 0.3, 1.3, 0.75)


def spell_death(variant):
    duration = 1.0
    drone = silence(duration)
    for semitone in (0, 1, 6):
        drone += sine(note_frequency(40 + semitone + variant), duration) * 0.35
    drone = lowpass(drone, 600) * attack_release(duration, 0.25, 0.4)
    whisper = sweep_bandpass(white_noise(duration), 900, 3000, 0.5) * attack_release(duration, 0.5, 0.25) * 0.5
    return finish(drone + whisper, 0.3, 1.5, 0.8)


def spell_poison(variant):
    duration = 0.7
    bubbles = silence(duration)
    for index in range(6):
        start = int((0.03 + index * 0.09 + rng.uniform(0, 0.03)) * 44100)
        length = 0.07
        blip = gliding_sine(220 + rng.uniform(0, 160) + variant * 30, 520 + rng.uniform(0, 200), length, 0.5)
        blip *= exponential_decay(length, 0.025) * attack_release(length, 0.004, 0.02)
        bubbles[start:start + len(blip)] += blip[: len(bubbles) - start] * 0.6
    ooze = bandpass(white_noise(duration), 150, 700) * attack_release(duration, 0.05, 0.4) * 0.7
    hiss = highpass(white_noise(duration), 3000) * exponential_decay(duration, 0.15) * 0.15
    return finish(bubbles + ooze + hiss, 0.15, 0.8, 0.8)


def spell_physical(variant):
    duration = 0.5
    sweep = whoosh(duration * 0.6, 300, 1800, 1.0)
    swing = np.concatenate([sweep, silence(duration - len(sweep) / 44100)])
    impact_start = int(duration * 0.45 * 44100)
    impact_length = duration - duration * 0.45
    impact = gliding_sine(120, 40, impact_length, 0.4) * exponential_decay(impact_length, 0.09) * 1.3
    impact += bandpass(white_noise(impact_length), 600, 3000) * exponential_decay(impact_length, 0.02) * 0.6
    swing[impact_start:impact_start + len(impact)] += impact[: len(swing) - impact_start]
    return finish(swing, 0.12, 0.7, 0.85)


def chime_sequence(notes, spacing, duration, decay, brightness=1.0, gain=0.4):
    output = silence(duration)
    for index, note in enumerate(notes):
        start = int(index * spacing * 44100)
        tone = bell(note_frequency(note), duration - index * spacing, decay, brightness) * gain
        output[start:start + len(tone)] += tone
    return output


def drop_item(variant):
    duration = 0.3
    clink = chime_sequence([86 + variant, 93 + variant], 0.04, duration, 0.08, 1.4, 0.4)
    return finish(clink, 0.1, 0.5, 0.55)


def drop_legendary(variant):
    duration = 1.6
    chimes = chime_sequence([74, 78, 81, 86], 0.09, duration, 0.7, 1.1, 0.45)
    glow = soft_glow([62, 69, 74], duration)
    return finish(chimes + glow, 0.3, 1.6, 0.9)


def drop_unique(variant):
    duration = 1.6
    chimes = chime_sequence([76, 83, 88, 91], 0.07, duration, 0.6, 1.3, 0.42)
    glow = soft_glow([64, 71, 76], duration)
    return finish(chimes + glow, 0.32, 1.6, 0.9)


def drop_profane(variant):
    duration = 2.4
    toll = bell(note_frequency(38), duration, 1.4, 0.9) * 0.9
    dissonance = chime_sequence([73, 74, 80], 0.12, duration, 0.9, 1.0, 0.3)
    resolve_start = int(0.7 * 44100)
    resolve = chime_sequence([81, 86, 89], 0.08, duration - 0.7, 0.8, 1.2, 0.35)
    dissonance[resolve_start:resolve_start + len(resolve)] += resolve
    rumble = lowpass(white_noise(duration), 120) * attack_release(duration, 0.4, 1.2) * 1.2
    return finish(toll + dissonance + rumble, 0.35, 2.2, 0.95)


def soft_glow(notes, duration):
    output = silence(duration)
    for note in notes:
        output += sine(note_frequency(note), duration) * 0.12
    return output * attack_release(duration, 0.3, 1.0)


def potion(variant):
    duration = 0.55
    gulps = silence(duration)
    for index in range(3):
        start = int((0.02 + index * 0.13) * 44100)
        length = 0.1
        gulp = gliding_sine(180 + index * 40 + variant * 20, 420 + index * 60, length, 0.7)
        gulp *= exponential_decay(length, 0.04) * attack_release(length, 0.006, 0.03)
        gulps[start:start + len(gulp)] += gulp
    sparkle = chime_sequence([88, 95], 0.05, duration, 0.15, 1.0, 0.15)
    return finish(gulps + sparkle, 0.12, 0.6, 0.75)


def level_up(variant):
    duration = 2.2
    notes = [62, 66, 69, 74, 78, 81]
    arpeggio = chime_sequence(notes, 0.08, duration, 0.9, 1.0, 0.3)
    melody = silence(duration)
    tone = flute(note_frequency(86), 1.3, 0.006) * 0.3
    start = int(0.5 * 44100)
    melody[start:start + len(tone)] += tone
    glow = soft_glow([50, 57, 62, 66], duration) * 1.5
    return finish(arpeggio + melody + glow, 0.35, 2.0, 0.9)


EFFECTS = {
    "attack_swing": (attack_swing, 3),
    "attack_bow": (attack_bow, 2),
    "attack_magic": (attack_magic, 3),
    "hit": (hit, 4),
    "hit_critical": (hit_critical, 2),
    "enemy_death": (enemy_death, 3),
    "player_hurt": (player_hurt, 2),
    "spell_fire": (spell_fire, 2),
    "spell_ice": (spell_ice, 2),
    "spell_lightning": (spell_lightning, 2),
    "spell_arcane": (spell_arcane, 2),
    "spell_death": (spell_death, 2),
    "spell_poison": (spell_poison, 2),
    "spell_physical": (spell_physical, 2),
    "drop_item": (drop_item, 2),
    "drop_legendary": (drop_legendary, 1),
    "drop_unique": (drop_unique, 1),
    "drop_profane": (drop_profane, 1),
    "potion": (potion, 2),
    "level_up": (level_up, 1),
}
