from pathlib import Path

import numpy
from PIL import Image
from scipy import ndimage

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
SKINS_DIRECTORY = PROJECT_DIRECTORY / "assets" / "skins"
REFERENCES_DIRECTORY = Path(__file__).resolve().parent / "skin_references"
FLAT_SKINS = ("duelist_blade", "duelist_shadow", "ranger")

FRAME_SIZE = 256
OUTLINE_LUMINANCE = 48
LIGHT_DIRECTION = numpy.array([-0.55, -0.72])
LIGHT_TINT = numpy.array([255, 240, 205], dtype=float)
SHADOW_TINT = numpy.array([30, 22, 54], dtype=float)
HIGHLIGHT_STRENGTH = 0.22
SHADOW_STRENGTH = 0.26
SKIN_PROTECTION = 0.35
SMOOTHING = 2.2
REGION_DEPTH = 14


def luminance(rgb):
    return rgb[..., 0] * 0.299 + rgb[..., 1] * 0.587 + rgb[..., 2] * 0.114


def color_regions(rgb, fill):
    quantized = (rgb // 24).astype(numpy.int32)
    keys = quantized[..., 0] * 10000 + quantized[..., 1] * 100 + quantized[..., 2]
    keys[~fill] = -1
    return keys


def region_facing(keys, fill):
    facing = numpy.zeros(keys.shape)
    for key in numpy.unique(keys[fill]):
        mask = keys == key
        labels, count = ndimage.label(mask)
        for label in range(1, count + 1):
            region = labels == label
            if region.sum() < 12:
                continue
            depth = numpy.minimum(ndimage.distance_transform_edt(region), REGION_DEPTH)
            smooth = ndimage.gaussian_filter(depth, SMOOTHING)
            slope_y, slope_x = numpy.gradient(smooth)
            facing[region] = -(slope_x[region] * LIGHT_DIRECTION[0] + slope_y[region] * LIGHT_DIRECTION[1])
    return facing


def silhouette_facing(fill):
    depth = numpy.minimum(ndimage.distance_transform_edt(fill), REGION_DEPTH * 2)
    smooth = ndimage.gaussian_filter(depth, SMOOTHING * 3)
    slope_y, slope_x = numpy.gradient(smooth)
    return -(slope_x * LIGHT_DIRECTION[0] + slope_y * LIGHT_DIRECTION[1])


def skin_mask(rgb):
    red, green, blue = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    return (red > 170) & (red > green + 15) & (green > blue + 10) & (blue > 90)


def shade_frame(frame):
    pixels = numpy.asarray(frame, dtype=float)
    rgb = pixels[..., :3]
    alpha = pixels[..., 3]
    fill = (alpha > 0) & (luminance(rgb) >= OUTLINE_LUMINANCE)
    facing = numpy.clip(region_facing(color_regions(rgb, fill), fill) * 0.9 + silhouette_facing(alpha > 0) * 0.4, -1, 1)
    facing[skin_mask(rgb)] *= SKIN_PROTECTION
    light = numpy.clip(facing, 0, 1)[..., None] * HIGHLIGHT_STRENGTH
    shadow = numpy.clip(-facing, 0, 1)[..., None] * SHADOW_STRENGTH
    shaded = rgb + (LIGHT_TINT - rgb) * light
    shaded = shaded + (SHADOW_TINT - shaded) * shadow
    result = rgb.copy()
    result[fill] = shaded[fill]
    output = numpy.dstack([numpy.clip(result, 0, 255), alpha]).astype(numpy.uint8)
    return Image.fromarray(output, "RGBA")


def shade_sheet(source_path, target_path):
    sheet = Image.open(source_path).convert("RGBA")
    shaded = sheet.copy()
    for top in range(0, sheet.size[1], FRAME_SIZE):
        for left in range(0, sheet.size[0], FRAME_SIZE):
            box = (left, top, left + FRAME_SIZE, top + FRAME_SIZE)
            shaded.paste(shade_frame(sheet.crop(box)), box[:2])
    shaded.save(target_path)


def main():
    for skin_id in FLAT_SKINS:
        target = SKINS_DIRECTORY / skin_id / "body.png"
        reference = REFERENCES_DIRECTORY / f"{skin_id}.png"
        if not reference.exists():
            REFERENCES_DIRECTORY.mkdir(parents=True, exist_ok=True)
            Image.open(target).save(reference)
        shade_sheet(reference, target)
        print(f"sombreada {skin_id}")


if __name__ == "__main__":
    main()
