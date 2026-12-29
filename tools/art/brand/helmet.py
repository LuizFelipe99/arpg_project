import math

import bmesh
import bpy
import numpy as np
from mathutils import Vector

FRONT_ANGLE = -math.pi / 2
DEPTH_SCALE = 1.12
TOP_HEIGHT = 1.22
WALL_THICKNESS = 0.07
SEGMENTS = 256
RINGS = 160

FACE_OPENING = [
    (0.0, -0.42), (0.075, -0.33), (0.105, -0.1), (0.115, 0.07), (0.2, 0.12), (0.42, 0.25), (0.66, 0.36),
    (0.7, 0.29), (0.6, 0.1), (0.42, -0.04), (0.25, -0.12), (0.2, -0.3), (0.17, -0.62), (0.15, -0.95), (0.2, -1.7),
]

HORN_PATH = [
    (0.8, 0.12, 0.5), (1.08, 0.08, 0.56), (1.38, 0.02, 0.72), (1.56, -0.06, 1.02),
    (1.55, -0.14, 1.38), (1.38, -0.2, 1.68), (1.16, -0.22, 1.86),
]


def radius_at(height):
    if height > 0.25:
        share = min(1.0, (height - 0.25) / (TOP_HEIGHT - 0.25))
        return max(0.0, 1.0 - share ** 2.3) ** 0.5
    share = (0.25 - height) / 1.7
    return 1.0 - 0.3 * share ** 1.35


def keel_at(angle, height):
    offset = math.remainder(angle - FRONT_ANGLE, math.tau)
    strength = 0.085 * min(1.0, max(0.0, (TOP_HEIGHT - height) / 0.35))
    return strength * math.exp(-(abs(offset) / 0.16) ** 1.4)


def bottom_at(angle):
    offset = abs(math.remainder(angle - FRONT_ANGLE, math.tau))
    cheek = 0.62 * math.exp(-((offset - 0.32) / 0.34) ** 2)
    neck = 0.18 * max(0.0, (offset - 1.6) / 1.54)
    return -0.72 - cheek - neck


def surface_point(angle, height, lift=0.0):
    radius = radius_at(height) + keel_at(angle, height) + lift
    return Vector((radius * math.cos(angle), radius * math.sin(angle) * DEPTH_SCALE, height))


def front_point(x, height, lift=0.0):
    low, high = 0.0, math.pi / 2
    for _ in range(40):
        middle = (low + high) / 2
        if surface_point(FRONT_ANGLE + middle, height).x < abs(x):
            low = middle
        else:
            high = middle
    side = 1 if x >= 0 else -1
    return surface_point(FRONT_ANGLE + side * low, height, lift)


def smooth_path(points, count):
    keys = np.linspace(0, 1, len(points))
    samples = np.linspace(0, 1, count)
    points = np.array(points, dtype=float)
    tangents = np.gradient(points, keys, axis=0)
    result = []
    for sample in samples:
        index = min(len(points) - 2, int(sample * (len(points) - 1)))
        width = keys[index + 1] - keys[index]
        share = (sample - keys[index]) / width
        square, cube = share ** 2, share ** 3
        result.append(
            (2 * cube - 3 * square + 1) * points[index]
            + (cube - 2 * square + share) * width * tangents[index]
            + (3 * square - 2 * cube) * points[index + 1]
            + (cube - square) * width * tangents[index + 1])
    return np.array(result)


def add_mesh(name, vertices, faces, material, is_smooth=True):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([tuple(vertex) for vertex in vertices], [], faces)
    mesh.update()
    created = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(created)
    created.data.materials.append(material)
    for polygon in mesh.polygons:
        polygon.use_smooth = is_smooth
    return created


def add_tube(name, path, radii, material, sides=24):
    path = [Vector(point) for point in path]
    vertices, faces = [], []
    normal = Vector((0, 1, 0))
    for index, point in enumerate(path):
        tangent = (path[min(index + 1, len(path) - 1)] - path[max(index - 1, 0)]).normalized()
        normal = (normal - tangent * normal.dot(tangent)).normalized()
        binormal = tangent.cross(normal)
        for side in range(sides):
            turn = math.tau * side / sides
            vertices.append(point + (normal * math.cos(turn) + binormal * math.sin(turn)) * radii[index])
    for index in range(len(path) - 1):
        for side in range(sides):
            following = (side + 1) % sides
            base, above = index * sides, (index + 1) * sides
            faces.append((base + side, base + following, above + following, above + side))
    faces.append(tuple(range(sides))[::-1])
    faces.append(tuple(range((len(path) - 1) * sides, len(path) * sides)))
    return add_mesh(name, vertices, faces, material)


def add_shell(material):
    vertices, faces = [], []
    for ring in range(RINGS + 1):
        share = ring / RINGS
        for segment in range(SEGMENTS):
            angle = math.tau * segment / SEGMENTS
            bottom = bottom_at(angle)
            height = TOP_HEIGHT - (TOP_HEIGHT - bottom) * share ** 1.35
            vertices.append(surface_point(angle, height))
    for ring in range(RINGS):
        for segment in range(SEGMENTS):
            following = (segment + 1) % SEGMENTS
            base, below = ring * SEGMENTS, (ring + 1) * SEGMENTS
            faces.append((base + segment, below + segment, below + following, base + following))
    shell = add_mesh("Shell", vertices, faces, material)
    thickness = shell.modifiers.new("Wall", "SOLIDIFY")
    thickness.thickness = WALL_THICKNESS
    thickness.offset = -1
    cutter = add_face_cutter(material)
    opening = shell.modifiers.new("Opening", "BOOLEAN")
    opening.operation = "DIFFERENCE"
    opening.solver = "EXACT"
    opening.object = cutter
    bpy.context.view_layer.objects.active = shell
    for modifier in ("Wall", "Opening"):
        bpy.ops.object.modifier_apply(modifier=modifier)
    bpy.data.objects.remove(cutter)
    return shell


def mirrored_opening():
    right = [tuple(point) for point in smooth_path(FACE_OPENING, 90)]
    left = [(-x, z) for x, z in reversed(right[1:])]
    return right + left


def add_face_cutter(material):
    outline = mirrored_opening()
    count = len(outline)
    vertices = [(x, -2.2, z) for x, z in outline] + [(x, -0.2, z) for x, z in outline]
    faces = [tuple(range(count)), tuple(range(count, 2 * count))[::-1]]
    faces += [(index, index + count, (index + 1) % count + count, (index + 1) % count) for index in range(count)]
    cutter = add_mesh("Cutter", vertices, faces, material, False)
    editable = bmesh.new()
    editable.from_mesh(cutter.data)
    bmesh.ops.recalc_face_normals(editable, faces=editable.faces)
    editable.to_mesh(cutter.data)
    editable.free()
    return cutter


def add_trims(gold, steel):
    for side in (-1, 1):
        rim = []
        for x, z in smooth_path(FACE_OPENING, 160):
            angle_point = front_point(side * x, z)
            angle = math.atan2(angle_point.y / DEPTH_SCALE, angle_point.x)
            if z < bottom_at(angle) + 0.01:
                break
            rim.append(front_point(side * x, z, 0.008))
        add_tube("Rim", rim, [0.03] * len(rim), gold, 14)

    limit = 0.215
    skirt = []
    for step in range(301):
        angle = FRONT_ANGLE + limit + (math.tau - 2 * limit) * step / 300
        skirt.append(surface_point(angle, bottom_at(angle) + 0.012, -0.015))
    add_tube("Skirt", skirt, [0.036] * len(skirt), gold, 14)

    for height, thickness in ((0.5, 0.026), (0.72, 0.026)):
        band = [surface_point(math.tau * step / 240, height, 0.012) for step in range(241)]
        add_tube("Band", band, [thickness] * len(band), gold, 12)
    for step in range(28):
        angle = math.tau * (step + 0.5) / 28
        add_rivet(surface_point(angle, 0.61, 0.012), 0.036, gold)

    crest = []
    for step in range(120):
        share = step / 119
        turn = math.pi * (0.02 + 0.8 * share)
        height = 0.74 + (TOP_HEIGHT - 0.74) * math.sin(min(turn, math.pi))
        front = surface_point(FRONT_ANGLE, height)
        depth = front.y if turn < math.pi / 2 else -front.y
        crest.append((0, depth, height + 0.02))
    crest_radii = [0.05 + 0.05 * math.sin(math.pi * step / 119) for step in range(120)]
    add_tube("Crest", crest, crest_radii, steel, 6)
    for x, z in ((0.33, -0.42), (0.4, -0.66), (0.42, -0.9), (0.74, -0.02), (0.78, -0.3)):
        for side in (-1, 1):
            add_rivet(front_point(side * x, z, 0.0), 0.03, gold)


def add_rivet(position, size, material):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=size, location=position)
    rivet = bpy.context.object
    rivet.data.materials.append(material)
    bpy.ops.object.shade_smooth()


def add_horns(horn, gold):
    path = smooth_path(HORN_PATH, 260)
    for side in (-1, 1):
        mirrored = [(side * x, y, z) for x, y, z in path]
        radii = []
        for step in range(len(path)):
            share = step / (len(path) - 1)
            ridge = 1 + 0.045 * (1 - share) * abs(math.sin(share * 46)) ** 0.6
            radii.append(max(0.004, 0.27 * (1 - share) ** 0.72 * ridge))
        add_tube("Horn", mirrored, radii, horn, 40)
        for start, lift in ((16, 0.02), (34, 0.012)):
            collar = mirrored[start:start + 9]
            swell = [radii[start + index] + lift + 0.03 * math.sin(math.pi * index / 8) for index in range(9)]
            add_tube("Collar", collar, swell, gold, 40)


def add_eyes(ember, void):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=64, ring_count=32, radius=1, location=(0, 0.12, -0.05))
    head = bpy.context.object
    head.scale = (0.8, 0.84, 1.0)
    head.data.materials.append(void)
    bpy.ops.object.shade_smooth()
    for side in (-1, 1):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=20, radius=1, location=(side * 0.37, -0.74, 0.115))
        eye = bpy.context.object
        eye.scale = (0.165, 0.05, 0.05)
        eye.rotation_euler = (0, -side * 0.42, side * 0.35)
        eye.data.materials.append(ember)
        bpy.ops.object.shade_smooth()
        light = bpy.data.lights.new("EyeGlow", "POINT")
        light.energy = 9
        light.color = (1.0, 0.27, 0.05)
        light.shadow_soft_size = 0.08
        glow = bpy.data.objects.new("EyeGlow", light)
        glow.location = (side * 0.38, -0.9, 0.12)
        bpy.context.collection.objects.link(glow)


def add_helmet(materials):
    existing = set(bpy.data.objects)
    add_shell(materials["steel"])
    add_trims(materials["gold"], materials["steel"])
    add_horns(materials["horn"], materials["gold"])
    add_eyes(materials["ember"], materials["void"])
    pivot = bpy.data.objects.new("Helmet", None)
    bpy.context.collection.objects.link(pivot)
    for part in set(bpy.data.objects) - existing - {pivot}:
        part.parent = pivot
    return pivot
