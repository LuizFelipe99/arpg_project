from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom

from fluid import smoothstep

OUTPUT_DIRECTORY = Path(__file__).resolve().parents[3] / "assets" / "effects" / "spells"


def heat_layers(heat, edge=(0.06, 0.3), main=(0.3, 0.55), core=(0.66, 0.92)):
    return [smoothstep(*limits, heat) for limits in (edge, main, core)]


def resize(layer, height, width):
    scale = (height / layer.shape[0], width / layer.shape[1])
    softened = gaussian_filter(layer, [max(0, 0.35 / ratio - 0.35) for ratio in scale])
    return np.clip(zoom(softened, scale, order=1), 0, 1)


def loop_frames(frames, count):
    overlap = len(frames) - count
    looped = [frame.copy() for frame in frames[:count]]
    for index in range(overlap):
        weight = (index + 1) / (overlap + 1)
        looped[index] = frames[index] * weight + frames[count + index] * (1 - weight)
    return looped


def fade_borders(layer, margin=0.06):
    height, width = layer.shape
    rows = np.minimum(np.arange(height), np.arange(height)[::-1]) / (height * margin)
    columns = np.minimum(np.arange(width), np.arange(width)[::-1]) / (width * margin)
    return layer * np.clip(rows, 0, 1)[:, None] * np.clip(columns, 0, 1)[None, :]


def save_sheet(name, frames, height, width):
    layer_count = len(frames[0])
    sheet = np.zeros((height * layer_count, width * len(frames)), np.float32)
    for column, layers in enumerate(frames):
        for row, layer in enumerate(layers):
            sheet[row * height:(row + 1) * height, column * width:(column + 1) * width] = fade_borders(resize(layer, height, width))
    alpha = (np.clip(sheet, 0, 1) * 255).round().astype(np.uint8)
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    Image.merge("LA", (Image.new("L", alpha.shape[::-1], 255), Image.fromarray(alpha))).save(
        OUTPUT_DIRECTORY / f"{name}.png", optimize=True)
