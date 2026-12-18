import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np
from scipy.io import wavfile

from effects import EFFECTS
from music import MUSIC
from synthesis import SAMPLE_RATE

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
EFFECTS_DIRECTORY = PROJECT_DIRECTORY / "assets" / "audio" / "effects"
MUSIC_DIRECTORY = PROJECT_DIRECTORY / "assets" / "audio" / "music"


def write_ogg(sound, destination, quality):
    stereo = sound if sound.ndim == 2 else np.stack([sound, sound], axis=1)
    pcm = (np.clip(stereo, -1.0, 1.0) * 32767).astype(np.int16)
    with tempfile.NamedTemporaryFile(suffix=".wav") as temporary:
        wavfile.write(temporary.name, SAMPLE_RATE, pcm)
        subprocess.run(
            ["ffmpeg", "-y", "-loglevel", "error", "-i", temporary.name, "-c:a", "libvorbis", "-q:a", str(quality),
             str(destination)],
            check=True)


def generate_effects(selected_ids):
    EFFECTS_DIRECTORY.mkdir(parents=True, exist_ok=True)
    for effect_id, (create, variant_count) in EFFECTS.items():
        if selected_ids and effect_id not in selected_ids:
            continue
        for variant in range(variant_count):
            write_ogg(create(variant), EFFECTS_DIRECTORY / f"{effect_id}_{variant + 1}.ogg", 5)
        print(f"efeito {effect_id}: {variant_count} variação(ões)")


def generate_music(selected_ids):
    MUSIC_DIRECTORY.mkdir(parents=True, exist_ok=True)
    for track_id, compose in MUSIC.items():
        if selected_ids and track_id not in selected_ids:
            continue
        write_ogg(compose(), MUSIC_DIRECTORY / f"{track_id}.ogg", 5)
        print(f"música {track_id}")


if __name__ == "__main__":
    requested_ids = set(sys.argv[1:])
    generate_effects(requested_ids)
    generate_music(requested_ids)
