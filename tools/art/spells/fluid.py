import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates


def smoothstep(low, high, values):
    ratio = np.clip((values - low) / (high - low), 0, 1)
    return ratio * ratio * (3 - 2 * ratio)


def value_noise(shape, cell, seed):
    generator = np.random.default_rng(seed)
    noise = gaussian_filter(generator.standard_normal(shape), cell, mode="wrap")
    return noise / (np.abs(noise).max() + 1e-6)



NOISE_TILE = 256


def sample_noise(rows, columns, seed, frequency):
    tile = np.zeros((NOISE_TILE, NOISE_TILE))
    for octave, weight in ((1, 1.0), (2, 0.5), (4, 0.25)):
        tile += weight * value_noise(tile.shape, 13 / octave, seed * 10 + octave)
    tile /= np.abs(tile).max()
    scale = NOISE_TILE / 8 * frequency / 2.4 * 2
    return map_coordinates(tile, (rows * scale, columns * scale), order=1, mode="grid-wrap") * 1.4



def loop_shift(frequency):
    return NOISE_TILE / (NOISE_TILE / 8 * frequency / 2.4 * 2)


def polar_grid(size):
    rows, columns = np.mgrid[0:size, 0:size].astype(np.float32)
    rows, columns = (rows - size / 2 + 0.5) / (size / 2), (columns - size / 2 + 0.5) / (size / 2)
    return np.hypot(rows, columns), np.arctan2(rows, columns), rows, columns


class Fluid:
    def __init__(self, height, width, buoyancy=0.0, swirl=0.35, cooling=0.985, drag=0.995, seed=1):
        self.shape = (height, width)
        self.rows, self.columns = np.mgrid[0:height, 0:width].astype(np.float32)
        self.velocity_x = np.zeros(self.shape, np.float32)
        self.velocity_y = np.zeros(self.shape, np.float32)
        self.heat = np.zeros(self.shape, np.float32)
        self.smoke = np.zeros(self.shape, np.float32)
        self.buoyancy, self.swirl, self.cooling, self.drag = buoyancy, swirl, cooling, drag
        self.seed, self.step_index = seed, 0
        frequency_y = np.fft.fftfreq(height)[:, None] * 2 * np.pi
        frequency_x = np.fft.rfftfreq(width)[None, :] * 2 * np.pi
        self.frequency = (frequency_y, frequency_x)
        squared = frequency_y ** 2 + frequency_x ** 2
        squared[0, 0] = 1
        self.inverse_laplacian = 1 / squared

    def advect(self, field):
        source = (self.rows - self.velocity_y, self.columns - self.velocity_x)
        return map_coordinates(field, source, order=1, mode="constant")

    def project(self):
        frequency_y, frequency_x = self.frequency
        spectrum_x, spectrum_y = np.fft.rfft2(self.velocity_x), np.fft.rfft2(self.velocity_y)
        divergence = (frequency_x * spectrum_x + frequency_y * spectrum_y) * self.inverse_laplacian
        self.velocity_x = np.fft.irfft2(spectrum_x - frequency_x * divergence, self.shape).astype(np.float32)
        self.velocity_y = np.fft.irfft2(spectrum_y - frequency_y * divergence, self.shape).astype(np.float32)

    def confine_vortices(self):
        curl = np.gradient(self.velocity_y, axis=1) - np.gradient(self.velocity_x, axis=0)
        slope_y, slope_x = np.gradient(np.abs(curl))
        length = np.hypot(slope_x, slope_y) + 1e-4
        self.velocity_x += self.swirl * slope_y / length * curl
        self.velocity_y -= self.swirl * slope_x / length * curl

    def step(self):
        self.step_index += 1
        self.velocity_y -= self.buoyancy * self.heat
        self.confine_vortices()
        self.project()
        moved_x, moved_y = self.advect(self.velocity_x), self.advect(self.velocity_y)
        self.heat = self.advect(self.heat) * self.cooling
        self.smoke = self.advect(self.smoke) * 0.99
        self.velocity_x, self.velocity_y = moved_x * self.drag, moved_y * self.drag

    def disturb(self, strength, cell=7):
        seed = self.seed * 1000 + self.step_index
        self.velocity_x += strength * value_noise(self.shape, cell, seed) * (self.heat > 0.05)
        self.velocity_y += strength * value_noise(self.shape, cell, seed + 500) * (self.heat > 0.05)
