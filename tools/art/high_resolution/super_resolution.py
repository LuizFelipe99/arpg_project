import urllib.request
from pathlib import Path

import cv2
import numpy as np
import torch
import torch.nn.functional as functional
from torch import nn

SCALE = 4
FEATURE_COUNT = 64
GROWTH_COUNT = 32
BLOCK_COUNT = 6
RESIDUAL_WEIGHT = 0.2
MODEL_PATH = Path.home() / ".cache" / "arpg_art" / "RealESRGAN_x4plus_anime_6B.pth"
MODEL_URL = (
    "https://github.com/xinntao/Real-ESRGAN/releases/download/v0.2.2.4/RealESRGAN_x4plus_anime_6B.pth"
)


def activate(features):
    return functional.leaky_relu(features, 0.2)


def convolution(input_count, output_count):
    return nn.Conv2d(input_count, output_count, 3, 1, 1)


class DenseBlock(nn.Module):
    def __init__(self):
        super().__init__()
        for index in range(1, 5):
            input_count = FEATURE_COUNT + (index - 1) * GROWTH_COUNT
            setattr(self, f"conv{index}", convolution(input_count, GROWTH_COUNT))
        self.conv5 = convolution(FEATURE_COUNT + 4 * GROWTH_COUNT, FEATURE_COUNT)

    def forward(self, features):
        layers = [features]
        for index in range(1, 5):
            layers.append(activate(getattr(self, f"conv{index}")(torch.cat(layers, 1))))
        return self.conv5(torch.cat(layers, 1)) * RESIDUAL_WEIGHT + features


class ResidualBlock(nn.Module):
    def __init__(self):
        super().__init__()
        self.rdb1 = DenseBlock()
        self.rdb2 = DenseBlock()
        self.rdb3 = DenseBlock()

    def forward(self, features):
        return self.rdb3(self.rdb2(self.rdb1(features))) * RESIDUAL_WEIGHT + features


class IllustrationNetwork(nn.Module):
    def __init__(self):
        super().__init__()
        self.conv_first = convolution(3, FEATURE_COUNT)
        self.body = nn.Sequential(*[ResidualBlock() for _ in range(BLOCK_COUNT)])
        self.conv_body = convolution(FEATURE_COUNT, FEATURE_COUNT)
        self.conv_up1 = convolution(FEATURE_COUNT, FEATURE_COUNT)
        self.conv_up2 = convolution(FEATURE_COUNT, FEATURE_COUNT)
        self.conv_hr = convolution(FEATURE_COUNT, FEATURE_COUNT)
        self.conv_last = convolution(FEATURE_COUNT, 3)

    def forward(self, image):
        features = self.conv_first(image)
        features = features + self.conv_body(self.body(features))
        features = activate(self.conv_up1(functional.interpolate(features, scale_factor=2)))
        features = activate(self.conv_up2(functional.interpolate(features, scale_factor=2)))
        return self.conv_last(activate(self.conv_hr(features)))


def load_network():
    if not MODEL_PATH.exists():
        MODEL_PATH.parent.mkdir(parents=True, exist_ok=True)
        urllib.request.urlretrieve(MODEL_URL, MODEL_PATH)
    network = IllustrationNetwork()
    network.load_state_dict(torch.load(MODEL_PATH, weights_only=True)["params_ema"])
    return network.eval()


class Illustrator:
    PADDING = 6
    COLOR_BLUR = 5.0
    BLEED_STEPS = 12
    SIMILAR_COLOR = 24
    PRESMOOTHING = 0.6
    FAINT_ALPHA = 10
    SOLID_ALPHA = 245

    def __init__(self):
        self.network = load_network()

    def redraw(self, pixels, keeps_texture, padding_mode="constant", gutter=0):
        padding = self.PADDING
        padded = np.pad(pixels, ((padding, padding), (padding, padding), (0, 0)), padding_mode)
        alpha = padded[..., 3]
        colors = self.bleed_colors(padded)
        source = np.dstack([colors, alpha])
        if keeps_texture:
            source = cv2.GaussianBlur(self.round_corners(source), (0, 0), self.PRESMOOTHING)
        size = (padded.shape[1] * SCALE, padded.shape[0] * SCALE)
        redrawn = cv2.resize(self.enlarge(source[..., :3]), size, interpolation=cv2.INTER_AREA)
        redrawn = self.restore_colors(redrawn, colors, alpha)
        redrawn_alpha = self.redraw_alpha(source[..., 3], size)
        margin = padding * SCALE - gutter
        return np.dstack([redrawn, redrawn_alpha])[margin:-margin, margin:-margin]

    def redraw_alpha(self, alpha, size):
        if alpha.min() == 255:
            return np.full((size[1], size[0]), 255, np.uint8)
        enlarged = cv2.resize(self.enlarge(np.dstack([alpha] * 3)), size, interpolation=cv2.INTER_AREA)[..., 0]
        enlarged[enlarged < self.FAINT_ALPHA] = 0
        enlarged[enlarged > self.SOLID_ALPHA] = 255
        return enlarged

    def enlarge(self, colors):
        tensor = torch.from_numpy(colors.astype(np.float32) / 255).permute(2, 0, 1)[None]
        with torch.inference_mode():
            enlarged = self.network(tensor)[0].clamp(0, 1)
        return (enlarged.permute(1, 2, 0).numpy() * 255).round().astype(np.uint8)

    def bleed_colors(self, pixels):
        weight = (pixels[..., 3] > 0).astype(np.float32)
        colors = pixels[..., :3].astype(np.float32) * weight[..., None]
        for _ in range(self.BLEED_STEPS):
            nearby_weight = cv2.blur(weight, (3, 3))
            nearby_colors = cv2.blur(colors, (3, 3))
            is_new = (weight == 0) & (nearby_weight > 0)
            colors[is_new] = nearby_colors[is_new] / nearby_weight[is_new][:, None]
            weight[is_new] = 1
        return colors.clip(0, 255).astype(np.uint8)

    def round_corners(self, pixels):
        padded = np.pad(pixels, ((1, 1), (1, 1), (0, 0)), "edge").astype(np.int32)
        center = padded[1:-1, 1:-1]
        top, bottom = padded[:-2, 1:-1], padded[2:, 1:-1]
        left, right = padded[1:-1, :-2], padded[1:-1, 2:]
        rounded = np.zeros((pixels.shape[0] * 2, pixels.shape[1] * 2, pixels.shape[2]), np.uint8)
        rounded[::2, ::2] = self.pick_corner(center, left, top, bottom, right)
        rounded[::2, 1::2] = self.pick_corner(center, top, right, left, bottom)
        rounded[1::2, ::2] = self.pick_corner(center, bottom, left, right, top)
        rounded[1::2, 1::2] = self.pick_corner(center, right, bottom, top, left)
        return rounded

    def pick_corner(self, center, first, second, after_first, after_second):
        def is_similar(one, other):
            return (np.abs(one - other).sum(-1) < self.SIMILAR_COLOR)[..., None]

        is_diagonal = is_similar(first, second) & ~is_similar(first, after_first) & ~is_similar(second, after_second)
        return np.where(is_diagonal, first, center)

    def restore_colors(self, redrawn, colors, alpha):
        size = (redrawn.shape[1], redrawn.shape[0])
        reference = cv2.resize(colors, size, interpolation=cv2.INTER_NEAREST).astype(np.float32)
        weight = cv2.resize((alpha > 0).astype(np.float32), size, interpolation=cv2.INTER_NEAREST) + 1e-3
        difference = (reference - redrawn.astype(np.float32)) * weight[..., None]
        correction = cv2.GaussianBlur(difference, (0, 0), self.COLOR_BLUR)
        correction /= cv2.GaussianBlur(weight, (0, 0), self.COLOR_BLUR)[..., None]
        return (redrawn + correction).clip(0, 255).astype(np.uint8)
