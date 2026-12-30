import math

import numpy as np
from mathutils import Vector
from skimage import measure

from helmet import add_mesh
from scene import to_world
from shapes import add_ball

RESOLUTION = 150
REACH = 1.5


class SkullField:
    def __init__(self):
        self.axis = np.linspace(-REACH, REACH, RESOLUTION)
        self.x, self.y, self.z = np.meshgrid(self.axis, self.axis, self.axis, indexing="ij")
        self.side = np.abs(self.x)

    def ellipsoid(self, center, radii, turn=0.0):
        x = self.side - center[0] if center[0] else self.x
        y, z = self.y - center[1], self.z - center[2]
        x, y = x * math.cos(turn) + y * math.sin(turn), y * math.cos(turn) - x * math.sin(turn)
        distance = np.sqrt((x / radii[0]) ** 2 + (y / radii[1]) ** 2 + (z / radii[2]) ** 2)
        return (distance - 1) * min(radii)

    def box(self, center, radii, rounding):
        x = np.abs(self.side - center[0] if center[0] else self.x) - radii[0] + rounding
        y = np.abs(self.y - center[1]) - radii[1] + rounding
        z = np.abs(self.z - center[2]) - radii[2] + rounding
        outside = np.sqrt(sum(np.maximum(axis, 0) ** 2 for axis in (x, y, z)))
        return outside + np.minimum(np.maximum.reduce([x, y, z]), 0) - rounding


def join(first, second, softness):
    share = np.clip(0.5 + 0.5 * (second - first) / softness, 0, 1)
    return second * (1 - share) + first * share - softness * share * (1 - share)


def carve(body, hole, softness):
    share = np.clip(0.5 - 0.5 * (body + hole) / softness, 0, 1)
    return body * (1 - share) - hole * share + softness * share * (1 - share)


def create_skull_mesh():
    field = SkullField()
    body = field.ellipsoid((0, 0.34, -0.1), (0.9, 0.72, 0.95))
    body = join(body, field.ellipsoid((0.38, 0.24, 0.66), (0.42, 0.13, 0.24), 0.42), 0.14)
    body = join(body, field.ellipsoid((0.56, -0.2, 0.4), (0.27, 0.17, 0.3), 0.35), 0.16)
    body = join(body, field.box((0, -0.5, 0.32), (0.36, 0.3, 0.38), 0.14), 0.18)
    body = join(body, field.box((0, -1.0, 0.24), (0.36, 0.16, 0.36), 0.12), 0.03)
    body = join(body, field.ellipsoid((0.5, -0.72, 0.0), (0.13, 0.38, 0.22), -0.25), 0.1)
    body = carve(body, field.ellipsoid((0.37, 0.0, 0.85), (0.3, 0.19, 0.62), 0.42), 0.05)
    body = carve(body, field.ellipsoid((0.075, -0.33, 0.85), (0.075, 0.15, 0.35), 0.28), 0.03)
    body = carve(body, field.ellipsoid((0.95, 0.1, 0.35), (0.14, 0.32, 0.4)), 0.12)
    body = carve(body, field.box((0, -0.835, 0.75), (0.34, 0.018, 0.35), 0.01), 0.02)
    for gap in (0, 0.115, 0.23):
        body = carve(body, field.box((gap, -0.83, 0.78), (0.012, 0.13, 0.2), 0.006), 0.02)
    vertices, faces, _, _ = measure.marching_cubes(body, 0, spacing=(field.axis[1] - field.axis[0],) * 3)
    return vertices - REACH, [tuple(int(index) for index in face)[::-1] for face in faces]


def add_skull(x, y, height, size, bone, ember):
    center = to_world(x, y, height)
    vertices, faces = create_skull_mesh()
    add_mesh("Skull", [center + Vector(vertex) * size for vertex in vertices], faces, bone)
    for side in (-1, 1):
        eye = center + Vector((side * 0.35, -0.02, 0.36)) * size
        add_ball(eye, 1, ember, (0.066 * size, 0.054 * size, 0.054 * size))
