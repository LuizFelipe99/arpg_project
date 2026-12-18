import numpy as np

from synthesis import (SAMPLE_RATE, add_reverb, attack_release, bell, exponential_decay, flute, frame_drum, hat,
                       kick, lowpass, note_frequency, pluck, sawtooth, snare, soft_clip, soft_pad, tom, to_stereo,
                       white_noise)

LOOP_TAIL_SECONDS = 5.0


class Arrangement:
    def __init__(self, beats_per_minute, bar_count, beats_per_bar=4):
        self.beat_seconds = 60.0 / beats_per_minute
        self.bar_seconds = self.beat_seconds * beats_per_bar
        self.loop_seconds = self.bar_seconds * bar_count
        self.bar_count = bar_count
        total_samples = int((self.loop_seconds + LOOP_TAIL_SECONDS) * SAMPLE_RATE)
        self.layers = {}
        self.total_samples = total_samples

    def layer(self, name):
        if name not in self.layers:
            self.layers[name] = np.zeros((self.total_samples, 2))
        return self.layers[name]

    def place(self, layer_name, sound, start_seconds, pan=0.0, gain=1.0):
        target = self.layer(layer_name)
        stereo = to_stereo(sound, pan) * gain
        start = int(start_seconds * SAMPLE_RATE)
        end = min(self.total_samples, start + len(stereo))
        if start >= self.total_samples:
            return
        target[start:end] += stereo[: end - start]

    def at(self, bar, beat=0.0):
        return bar * self.bar_seconds + beat * self.beat_seconds

    def mix(self, reverb_settings, master_gain=1.0):
        output = np.zeros((self.total_samples, 2))
        for name, layer in self.layers.items():
            mix, decay = reverb_settings.get(name, (0.0, 1.0))
            output += add_reverb(layer, mix, decay) if mix > 0 else layer
        loop_samples = int(self.loop_seconds * SAMPLE_RATE)
        looped = output[:loop_samples].copy()
        tail = output[loop_samples:]
        looped[: len(tail)] += tail[: loop_samples]
        looped = soft_clip(looped * master_gain, 1.1)
        return looped / np.max(np.abs(looped)) * 0.85


def chord_notes(root, quality):
    intervals = {
        "major": (0, 4, 7),
        "minor": (0, 3, 7),
        "major7": (0, 4, 7, 11),
        "minor7": (0, 3, 7, 10),
        "sus2": (0, 2, 7),
        "sus4": (0, 5, 7),
        "add9": (0, 4, 7, 14),
        "minor_add9": (0, 3, 7, 14),
    }
    return [root + interval for interval in intervals[quality]]


def compose_town():
    song = Arrangement(72, 16)
    progression = [(62, "add9"), (59, "minor7"), (55, "major7"), (57, "sus4")]
    melody = [
        [(74, 0, 1.5), (76, 1.5, 0.5), (78, 2, 2)],
        [(76, 0, 1), (74, 1, 1), (71, 2, 2)],
        [(71, 0, 1.5), (74, 1.5, 0.5), (76, 2, 1), (74, 3, 1)],
        [(73, 0, 3), (69, 3, 1)],
    ]
    for bar in range(song.bar_count):
        root, quality = progression[(bar // 2) % len(progression)]
        notes = chord_notes(root, quality)
        if bar % 2 == 0:
            pad = soft_pad([note_frequency(note - 12) for note in notes], song.bar_seconds * 2 + 1.0, 1400, 1.0, 1.2)
            song.place("pad", pad, song.at(bar), 0.0, 0.32)
            bass = pluck(note_frequency(root - 24), song.bar_seconds * 2, 1.6, 6, 0.4)
            song.place("bass", bass, song.at(bar), 0.0, 0.5)
        arpeggio_notes = (notes + [notes[0] + 12, notes[1] + 12])[:6]
        pattern = [0, 1, 2, 3, 4, 3, 2, 1]
        for step, index in enumerate(pattern):
            note = arpeggio_notes[index % len(arpeggio_notes)]
            harp = pluck(note_frequency(note), 1.6, 0.9, 10, 0.55)
            song.place("harp", harp, song.at(bar, step * 0.5), -0.25 + 0.5 * (step % 2), 0.22)
        if 4 <= bar % 8:
            for note, beat, length in melody[bar % 4]:
                tone = flute(note_frequency(note), length * song.beat_seconds + 0.2)
                song.place("melody", tone, song.at(bar, beat), 0.15, 0.24)
        if bar % 4 == 3:
            song.place("bells", bell(note_frequency(86), 3.0, 1.2, 0.7), song.at(bar, 3), 0.4, 0.12)
    return song.mix({"pad": (0.3, 2.5), "harp": (0.3, 2.2), "melody": (0.35, 2.5), "bells": (0.5, 3.0),
                     "bass": (0.1, 1.5)})


def compose_hunt():
    song = Arrangement(84, 24)
    progression = [(57, "minor"), (53, "major"), (50, "minor"), (52, "sus4")]
    drone = soft_pad([note_frequency(45), note_frequency(52)], song.loop_seconds + 2.0, 700, 3.0, 2.0)
    song.place("drone", drone, 0.0, 0.0, 0.35)
    motif = [(69, 0), (72, 1), (71, 2), (67, 3)]
    for bar in range(song.bar_count):
        root, quality = progression[bar % len(progression)]
        notes = chord_notes(root, quality)
        pad = soft_pad([note_frequency(note - 12) for note in notes], song.bar_seconds + 1.2, 900, 0.8, 1.0)
        song.place("pad", pad, song.at(bar), 0.0, 0.22)
        for eighth in range(8):
            accent = 1.0 if eighth % 4 == 0 else 0.6
            pulse = lowpass(sawtooth(note_frequency(root - 24), 0.22), 400) * exponential_decay(0.22, 0.07)
            song.place("pulse", pulse, song.at(bar, eighth * 0.5), 0.0, 0.3 * accent)
        song.place("drums", frame_drum(0.6), song.at(bar, 0), -0.1, 0.55)
        song.place("drums", frame_drum(0.5) * 0.6, song.at(bar, 2.5), 0.1, 0.4)
        if bar % 4 == 3:
            song.place("drums", tom(note_frequency(40), 0.6), song.at(bar, 3), 0.2, 0.4)
            song.place("drums", tom(note_frequency(36), 0.6), song.at(bar, 3.5), -0.2, 0.4)
        if bar >= 8 and bar % 4 in (0, 1):
            for note, beat in motif:
                tone = bell(note_frequency(note), 2.2, 0.8, 0.6)
                song.place("bells", tone, song.at(bar, beat), 0.35, 0.12)
        if bar >= 16:
            for step in range(8):
                note = notes[step % len(notes)] + 12
                arp = pluck(note_frequency(note), 0.8, 0.4, 8, 0.5)
                song.place("arp", arp, song.at(bar, step * 0.5), -0.3 + 0.6 * (step % 2), 0.12)
    return song.mix({"drone": (0.4, 3.0), "pad": (0.35, 2.8), "pulse": (0.1, 1.2), "drums": (0.2, 1.5),
                     "bells": (0.55, 3.0), "arp": (0.3, 2.0)})


def strings_staccato(frequency, duration):
    body = sawtooth(frequency, duration, -5) + sawtooth(frequency, duration, 5)
    return lowpass(body, 2200) * attack_release(duration, 0.01, duration * 0.6) * 0.5


def brass_stab(notes, duration):
    body = np.zeros(int(duration * SAMPLE_RATE))
    for note in notes:
        body += sawtooth(note_frequency(note), duration, -4) + sawtooth(note_frequency(note), duration, 4)
    envelope = attack_release(duration, 0.06, duration * 0.5)
    brightness = lowpass(body / len(notes), 1600) * envelope
    return brightness


def compose_boss():
    song = Arrangement(128, 32)
    progression = [(50, "minor"), (46, "major"), (48, "major"), (45, "major")]
    lead = [(74, 0, 1.5), (72, 1.5, 0.5), (70, 2, 1), (69, 3, 1)]
    lead_answer = [(65, 0, 1), (67, 1, 1), (69, 2, 2)]
    for bar in range(song.bar_count):
        root, quality = progression[(bar // 2) % len(progression)]
        notes = chord_notes(root, quality)
        for beat in range(4):
            song.place("drums", kick(0.45), song.at(bar, beat), 0.0, 0.8 if beat % 2 == 0 else 0.0)
        song.place("drums", kick(0.4), song.at(bar, 2.75), 0.0, 0.5)
        song.place("drums", snare(0.3), song.at(bar, 1), 0.05, 0.45)
        song.place("drums", snare(0.3), song.at(bar, 3), 0.05, 0.45)
        for eighth in range(8):
            song.place("hats", hat(0.08), song.at(bar, eighth * 0.5), 0.3, 0.18 if eighth % 2 else 0.1)
        if bar % 4 == 3:
            for index, frequency in enumerate([180, 150, 120, 95]):
                song.place("drums", tom(frequency, 0.4), song.at(bar, 2 + index * 0.5), -0.3 + index * 0.2, 0.55)
        for sixteenth in range(16):
            note = notes[[0, 1, 2, 1][sixteenth % 4]]
            stab = strings_staccato(note_frequency(note), 0.12)
            song.place("strings", stab, song.at(bar, sixteenth * 0.25), -0.2 + 0.4 * (sixteenth % 2), 0.16)
        for eighth in range(8):
            bass_note = root - 24 + (12 if eighth % 2 else 0)
            bass = lowpass(sawtooth(note_frequency(bass_note), 0.25), 500) * exponential_decay(0.25, 0.1)
            song.place("bass", bass, song.at(bar, eighth * 0.5), 0.0, 0.32)
        if bar % 2 == 0:
            song.place("brass", brass_stab([note - 12 for note in notes], song.beat_seconds * 1.5), song.at(bar),
                       0.0, 0.28)
        if bar >= 16:
            phrase = lead if bar % 2 == 0 else lead_answer
            for note, beat, length in phrase:
                tone = brass_stab([note], length * song.beat_seconds + 0.1)
                song.place("lead", tone, song.at(bar, beat), 0.1, 0.22)
        if bar % 8 == 0:
            swell = lowpass(white_noise(song.bar_seconds), 1200) * attack_release(song.bar_seconds, song.bar_seconds * 0.9, 0.05)
            song.place("fx", swell, song.at(bar - 1) if bar > 0 else song.at(song.bar_count - 1), 0.0, 0.08)
    return song.mix({"drums": (0.12, 1.2), "hats": (0.1, 1.0), "strings": (0.2, 1.6), "bass": (0.05, 1.0),
                     "brass": (0.3, 2.0), "lead": (0.3, 2.0), "fx": (0.3, 2.0)}, 1.1)


MUSIC = {
    "town": compose_town,
    "hunt": compose_hunt,
    "boss": compose_boss,
}
