import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

from super_resolution import SCALE, Illustrator

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
ORIGINALS_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals"
ASSETS_DIRECTORY = PROJECT_DIRECTORY / "assets"
ENEMIES_PATH = PROJECT_DIRECTORY / "data" / "enemies.json"
RESOURCE_PREFIX = "res://assets/"

GROUND_BLOCK_SIZE = 2
GROUND_CELL_SIZE = 24
GROUND_GUTTER = 16
EFFECT_FRAME_SIZE = 32
TOWN_STAND_WIDTH = 84
MAP_CHUNK_SIZE = 130
MAP_CHUNK_OVERLAP = 32
CLEAN_FOLDERS = ("sprites", "effects")
DETAILED_SPRITES = (
    "cave", "fountain", "gate_", "house", "lava_pool", "training_dummy", "waypoint_", "workbench")
ENLARGED_BLOCK_SIZES = {"ui": 2}
CREATURE_FOLDERS = ("beasts", "orcs", "ember_orcs", "skeletons", "undead")


def find_sheet_grids():
    grids = {}
    for enemy in json.loads(ENEMIES_PATH.read_text(encoding="utf-8")):
        animation = enemy.get("animation")
        if animation is None:
            continue
        for path in (enemy["texturePath"], animation.get("eliteTexturePath")):
            if path is not None:
                grids[path.removeprefix(RESOURCE_PREFIX)] = (animation["columnCount"], animation["rowCount"])
    return grids


def redraw_cell(illustrator, cell, keeps_texture):
    solid_rows = np.flatnonzero(cell[..., 3].any(1))
    redrawn = np.zeros((cell.shape[0] * SCALE, cell.shape[1] * SCALE, 4), np.uint8)
    if solid_rows.size == 0:
        return redrawn
    solid_columns = np.flatnonzero(cell[..., 3].any(0))
    top, bottom = solid_rows[0], solid_rows[-1] + 1
    left, right = solid_columns[0], solid_columns[-1] + 1
    redrawn[top * SCALE:bottom * SCALE, left * SCALE:right * SCALE] = illustrator.redraw(
        cell[top:bottom, left:right], keeps_texture)
    return redrawn


def map_cells(pixels, column_count, row_count, redraw):
    height, width = pixels.shape[0] // row_count, pixels.shape[1] // column_count
    finished_cells = {}
    rows = []
    for row in range(row_count):
        cells = []
        for column in range(column_count):
            cell = pixels[row * height:(row + 1) * height, column * width:(column + 1) * width]
            key = cell.tobytes()
            if key not in finished_cells:
                finished_cells[key] = redraw(cell)
            cells.append(finished_cells[key])
        rows.append(np.hstack(cells))
    return np.vstack(rows)


def redraw_ground(illustrator, pixels, padding_mode):
    native = pixels[::GROUND_BLOCK_SIZE, ::GROUND_BLOCK_SIZE]
    column_count = native.shape[1] // GROUND_CELL_SIZE
    row_count = native.shape[0] // GROUND_CELL_SIZE
    return map_cells(
        native,
        column_count,
        row_count,
        lambda cell: illustrator.redraw(
            np.ascontiguousarray(cell), True, padding_mode, GROUND_GUTTER))


def redraw_enlarged_sprite(illustrator, pixels, block_size):
    solid_rows, solid_columns = pixels[..., 3].any(1), pixels[..., 3].any(0)
    top, left = int(np.argmax(solid_rows)), int(np.argmax(solid_columns))
    bottom = pixels.shape[0] - int(np.argmax(solid_rows[::-1]))
    right = pixels.shape[1] - int(np.argmax(solid_columns[::-1]))
    native = pixels[top:bottom:block_size, left:right:block_size]
    sprite = Image.fromarray(illustrator.redraw(np.ascontiguousarray(native), False))
    result = Image.new("RGBA", (pixels.shape[1], pixels.shape[0]))
    result.paste(sprite.resize((right - left, bottom - top), Image.LANCZOS), (left, top))
    return np.array(result)


def fade_edges(length, overlap):
    distance = np.minimum(np.arange(length), np.arange(length)[::-1]) + 1
    return np.minimum(1, distance / overlap).astype(np.float32)


def redraw_map(illustrator, pixels):
    height, width = pixels.shape[:2]
    blended = np.zeros((height * SCALE, width * SCALE, 4), np.float32)
    weights = np.zeros((height * SCALE, width * SCALE, 1), np.float32)
    for top in range(0, height, MAP_CHUNK_SIZE):
        for left in range(0, width, MAP_CHUNK_SIZE):
            chunk = pixels[top:top + MAP_CHUNK_SIZE + MAP_CHUNK_OVERLAP, left:left + MAP_CHUNK_SIZE + MAP_CHUNK_OVERLAP]
            redrawn = illustrator.redraw(chunk, False, "edge")
            weight = np.outer(
                fade_edges(redrawn.shape[0], MAP_CHUNK_OVERLAP * SCALE),
                fade_edges(redrawn.shape[1], MAP_CHUNK_OVERLAP * SCALE))[..., None]
            area = np.s_[top * SCALE:top * SCALE + redrawn.shape[0], left * SCALE:left * SCALE + redrawn.shape[1]]
            blended[area] += redrawn * weight
            weights[area] += weight
    return (blended / weights).round().astype(np.uint8)


def redraw_asset(illustrator, relative_path, pixels, grids):
    folder = relative_path.split("/")[0]
    if relative_path == "maps/world.png":
        return redraw_map(illustrator, pixels)
    if relative_path.endswith("_liquid.png") or "/fringe_" in relative_path:
        return redraw_ground(illustrator, pixels, "edge")
    if folder in ENLARGED_BLOCK_SIZES:
        return redraw_enlarged_sprite(illustrator, pixels, ENLARGED_BLOCK_SIZES[folder])
    if folder == "tiles":
        return redraw_ground(illustrator, pixels, "wrap")
    is_creature = relative_path in grids or relative_path.split("/")[1] in CREATURE_FOLDERS
    is_detailed = relative_path.split("/")[-1].startswith(DETAILED_SPRITES)
    keeps_texture = is_detailed or (folder not in CLEAN_FOLDERS and not is_creature)
    column_count, row_count = grids.get(relative_path, (1, 1))
    if folder == "effects":
        column_count = pixels.shape[1] // EFFECT_FRAME_SIZE
    if relative_path.startswith("pixel_crawler/town/") and pixels.shape[1] == TOWN_STAND_WIDTH * 4:
        column_count = 4
    return map_cells(
        pixels, column_count, row_count, lambda cell: redraw_cell(illustrator, np.ascontiguousarray(cell), keeps_texture))


def main():
    requested_names = sys.argv[1:]
    grids = find_sheet_grids()
    illustrator = Illustrator()
    for original_path in sorted(ORIGINALS_DIRECTORY.rglob("*.png")):
        relative_path = original_path.relative_to(ORIGINALS_DIRECTORY).as_posix()
        if requested_names and not any(name in relative_path for name in requested_names):
            continue
        pixels = np.array(Image.open(original_path).convert("RGBA"))
        target_path = ASSETS_DIRECTORY / relative_path
        target_path.parent.mkdir(parents=True, exist_ok=True)
        redrawn = redraw_asset(illustrator, relative_path, pixels, grids)
        redrawn[redrawn[..., 3] == 0] = 0
        Image.fromarray(redrawn).save(target_path, optimize=True)
        print(relative_path, flush=True)


if __name__ == "__main__":
    main()
