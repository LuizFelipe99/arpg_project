import argparse
import math
import random
import sys
from pathlib import Path

import bpy
from mathutils import Vector, noise

sys.path.insert(0, str(Path(__file__).parent))

from helmet import add_helmet, add_mesh, add_tube
from materials import create_materials

LAUNCHER_ASPECT = 1.6875
PANORAMA_ASPECT = 3
RING_CENTER = Vector((0, 1.3, 0))
RING_BLOCKS = 20
RING_INNER, RING_OUTER, RING_DEPTH = 2.32, 3.06, 0.62
RUNE_RADIUS = 2.84
COLUMNS = [
    (-4.5, 2.6, 0.46, 5.2, 1.0), (4.6, 2.9, 0.46, 4.1, 5.0), (-6.9, 5.4, 0.55, 3.4, 9.0),
    (6.8, 5.0, 0.55, 6.0, 13.0), (-9.4, 8.5, 0.6, 6.4, 17.0), (9.8, 9.0, 0.6, 5.0, 21.0),
    (-11.2, 5.8, 0.6, 4.6, 25.0), (11.6, 5.6, 0.6, 3.2, 29.0), (-15.0, 10.0, 0.7, 5.6, 33.0), (14.8, 10.5, 0.7, 6.8, 37.0),
]


def prepare_scene(width, height, samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.preferences.addon_enable(module="cycles")
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "16"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.012, 0.014, 0.022, 1)
    scene.world = world
    return scene


def aim(target_object, target):
    direction = Vector(target) - target_object.location
    target_object.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def add_light(position, target, size, energy, color):
    light = bpy.data.lights.new("Light", "AREA")
    light.size = size
    light.energy = energy
    light.color = color
    lamp = bpy.data.objects.new("Light", light)
    lamp.location = position
    lamp.visible_camera = False
    bpy.context.collection.objects.link(lamp)
    aim(lamp, target)


def add_camera(position, target, lens):
    camera = bpy.data.cameras.new("Camera")
    camera.lens = lens
    holder = bpy.data.objects.new("Camera", camera)
    holder.location = position
    bpy.context.collection.objects.link(holder)
    aim(holder, target)
    bpy.context.scene.camera = holder


def add_lights():
    add_light((-1.8, -5.0, 4.2), (0, 0, 0.3), 2.4, 330, (1.0, 0.93, 0.88))
    add_light((-4.2, 1.8, 2.4), (0, 0, 0.4), 2.2, 760, (1.0, 0.4, 0.12))
    add_light((4.2, 1.6, 1.6), (0, 0, 0.4), 2.2, 760, (1.0, 0.4, 0.12))
    add_light((1.0, -3.4, -2.8), (0, 0, -0.4), 2.4, 110, (1.0, 0.46, 0.2))


def build_icon():
    helmet = add_helmet(create_materials())
    helmet.rotation_euler = (0, 0, math.radians(13))
    add_lights()
    add_camera((0, -9.2, -0.35), (0, 0, 0.3), 88)


def roughen(stone, seed, strength, scale):
    for vertex in stone.data.vertices:
        position = vertex.co * scale + Vector((seed, seed * 0.37, 0))
        vertex.co += noise.noise_vector(position) * strength
        vertex.co += noise.noise_vector(position * 4.3) * strength * 0.35


def add_ground(rock):
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=520, y_subdivisions=220, size=1)
    ground = bpy.context.object
    for vertex in ground.data.vertices:
        x, y = vertex.co.x * 60, vertex.co.y * 22 + 5
        rough = noise.fractal(Vector((x * 0.5, y * 0.5, 3.1)), 0.9, 2.1, 7)
        vertex.co = Vector((x, y, -3.05 + 0.2 * rough))
    ground.data.materials.append(rock)
    bpy.ops.object.shade_smooth()


def add_slab(rock, radius, bottom, top, center_y, seed):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=12, radius=radius, depth=top - bottom, location=(0, center_y, (top + bottom) / 2))
    slab = bpy.context.object
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.subdivide(number_cuts=10)
    bpy.ops.object.mode_set(mode="OBJECT")
    roughen(slab, seed, 0.045, 1.6)
    slab.data.materials.append(rock)


def add_column(rock, x, y, radius, height, seed):
    vertices, faces = [], []
    sides, rings = 48, 70
    for ring in range(rings + 1):
        share = ring / rings
        for side in range(sides):
            turn = math.tau * side / sides
            flute = 1 - 0.06 * abs(math.sin(turn * 6))
            foot = 1 + 0.28 * max(0, 1 - share * height / 0.35)
            broken = 0.55 * noise.noise(Vector((math.cos(turn) * 1.4, math.sin(turn) * 1.4, seed))) if ring == rings else 0
            size = radius * flute * foot
            vertices.append((x + size * math.cos(turn), y + size * math.sin(turn), -3.1 + share * height + broken))
    for ring in range(rings):
        for side in range(sides):
            following = (side + 1) % sides
            base, above = ring * sides, (ring + 1) * sides
            faces.append((base + side, base + following, above + following, above + side))
    faces.append(tuple(range(rings * sides, (rings + 1) * sides)))
    column = add_mesh("Column", vertices, faces, rock, False)
    roughen(column, seed, 0.05, 1.8)


def ring_point(radius, angle, depth):
    return Vector((
        RING_CENTER.x + radius * math.sin(angle), RING_CENTER.y + depth, RING_CENTER.z + radius * math.cos(angle)))


def add_ring_block(rock, index):
    width = math.tau / RING_BLOCKS
    start, end = (index - 0.5) * width + 0.012, (index + 0.5) * width - 0.012
    steps = 14
    vertices, faces = [], []
    corner_index = {}
    for along in range(steps + 1):
        angle = start + (end - start) * along / steps
        for across in range(steps + 1):
            radius = RING_INNER + (RING_OUTER - RING_INNER) * across / steps
            for side, depth in enumerate((-RING_DEPTH / 2, RING_DEPTH / 2)):
                corner_index[along, across, side] = len(vertices)
                vertices.append(ring_point(radius, angle, depth))
    for along in range(steps):
        for across in range(steps):
            corners = [(along, across), (along + 1, across), (along + 1, across + 1), (along, across + 1)]
            faces.append([corner_index[a, b, 0] for a, b in corners])
            faces.append([corner_index[a, b, 1] for a, b in reversed(corners)])
    for step in range(steps):
        for across in (0, steps):
            faces.append([corner_index[step, across, 0], corner_index[step + 1, across, 0],
                          corner_index[step + 1, across, 1], corner_index[step, across, 1]])
        for along in (0, steps):
            faces.append([corner_index[along, step, 0], corner_index[along, step + 1, 0],
                          corner_index[along, step + 1, 1], corner_index[along, step, 1]])
    block = add_mesh("Block", vertices, faces, rock, False)
    roughen(block, index * 3.7, 0.035, 2.2)
    bevel = block.modifiers.new("Bevel", "BEVEL")
    bevel.width = 0.02
    bevel.limit_method = "ANGLE"


def add_rune(material, index, generator):
    center = index * math.tau / RING_BLOCKS
    corners = [(across, along) for across in (-1, 0, 1) for along in (-1, 0, 1)]
    strokes = [((-1, 0), (1, 0))] + [tuple(generator.sample(corners, 2)) for _ in range(3)]
    for stroke in strokes:
        path = [
            ring_point(RUNE_RADIUS + across * 0.115, center + along * 0.032, -RING_DEPTH / 2 - 0.03)
            for across, along in stroke]
        add_tube("Rune", path, [0.014, 0.014], material, 8)


def add_portal(materials):
    generator = random.Random(29)
    for index in range(RING_BLOCKS):
        add_ring_block(materials["rock"], index)
        add_rune(materials["rune"], index, generator)
    groove = [ring_point(2.52, math.tau * step / 240, -RING_DEPTH / 2 - 0.005) for step in range(241)]
    add_tube("Groove", groove, [0.045] * 241, materials["void"], 12)


def add_altar(materials):
    helmet = add_helmet(materials)
    helmet.location = (0, -0.35, -0.1)
    helmet.scale = (0.92, 0.92, 0.92)
    helmet.rotation_euler = (math.radians(-3), 0, 0)
    add_slab(materials["rock"], 1.0, -2.0, -1.32, -0.35, 3.0)
    add_slab(materials["rock"], 1.4, -2.45, -2.0, -0.25, 8.0)


def build_portal(aspect, has_altar=True):
    materials = create_materials()
    if has_altar:
        add_altar(materials)
    add_portal(materials)
    add_ground(materials["rock"])
    add_slab(materials["rock"], 4.3, -3.2, -2.43, 0.9, 12.0)
    for column in COLUMNS:
        add_column(materials["rock"], *column)
    add_light((0, 1.5, 0.1), (0, -6, 0.1), 3.6, 420, (1.0, 0.36, 0.1))
    add_light((-3.4, -5.6, 4.4), (0, 0, 0.1), 2.6, 420, (1.0, 0.92, 0.88))
    add_light((4.8, -3.6, 1.6), (0, 0, 0), 2.6, 260, (1.0, 0.56, 0.36))
    add_light((0, 9.0, 7.0), (0, 2, -3), 9.0, 900, (1.0, 0.34, 0.16))
    narrowing = LAUNCHER_ASPECT / aspect
    add_camera((0, -13.0, 0), (0, 0, 0), 39 * narrowing)
    bpy.context.scene.camera.data.shift_y = -0.042 * narrowing


SCENES = {
    "icon": (build_icon, 1),
    "banner": (lambda: build_portal(LAUNCHER_ASPECT), LAUNCHER_ASPECT),
    "panorama": (lambda: build_portal(PANORAMA_ASPECT), PANORAMA_ASPECT),
    "hall": (lambda: build_portal(PANORAMA_ASPECT, has_altar=False), PANORAMA_ASPECT),
}


def parse_arguments():
    parser = argparse.ArgumentParser()
    parser.add_argument("--scene", choices=tuple(SCENES), required=True)
    parser.add_argument("--output", required=True)
    parser.add_argument("--size", type=int, default=1024)
    parser.add_argument("--samples", type=int, default=160)
    return parser.parse_args()


def main():
    arguments = parse_arguments()
    build, aspect = SCENES[arguments.scene]
    scene = prepare_scene(int(arguments.size * aspect), arguments.size, arguments.samples)
    build()
    scene.render.filepath = str(Path(arguments.output).resolve())
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
