import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector, noise

sys.path.insert(0, str(Path(__file__).parent))

from helmet import add_helmet, add_mesh, add_tube
from materials import create_materials

BOULDERS = [
    (1.3, -0.75, -1.35, 0.55, 1.0), (4.35, -0.7, -1.35, 0.62, 4.0), (5.6, 0.9, -1.2, 1.0, 7.0),
    (-0.6, 0.9, -1.7, 0.6, 11.0), (-4.4, 1.6, -1.65, 0.8, 15.0), (-2.6, -1.3, -1.95, 0.42, 21.0),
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
    add_light((-1.8, -5.0, 4.2), (0, 0, 0.3), 2.4, 330, (1.0, 0.9, 0.8))
    add_light((-4.2, 1.8, 2.4), (0, 0, 0.4), 2.2, 620, (0.35, 0.55, 1.0))
    add_light((4.2, 1.6, 1.6), (0, 0, 0.4), 2.2, 760, (1.0, 0.36, 0.1))
    add_light((1.0, -3.4, -2.8), (0, 0, -0.4), 2.4, 130, (1.0, 0.3, 0.08))


def build_icon():
    helmet = add_helmet(create_materials())
    helmet.rotation_euler = (0, 0, math.radians(13))
    add_lights()
    add_camera((0, -9.2, -0.35), (0, 0, 0.3), 88)


def add_ground(rock):
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=260, y_subdivisions=200, size=1, location=(0, 0, 0))
    ground = bpy.context.object
    for vertex in ground.data.vertices:
        x, y = vertex.co.x * 26, vertex.co.y * 16 + 2.5
        rough = noise.fractal(Vector((x * 0.55, y * 0.55, 3.1)), 0.9, 2.1, 7)
        mound = 1.15 * math.exp(-((x - 2.6) / 2.3) ** 2 - (y / 2.0) ** 2)
        vertex.co = Vector((x, y, -1.95 + 0.34 * rough + mound))
    ground.data.materials.append(rock)
    bpy.ops.object.shade_smooth()


def add_boulders(rock):
    for x, y, z, size, seed in BOULDERS:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=size, location=(x, y, z))
        boulder = bpy.context.object
        for vertex in boulder.data.vertices:
            swell = noise.fractal(vertex.co / size * 0.9 + Vector((seed, 0, 0)), 1.0, 2.0, 6)
            crack = noise.cell(vertex.co / size * 1.3 + Vector((seed, 1, 2)))
            vertex.co *= 1 + 0.3 * swell + 0.09 * crack
        boulder.data.materials.append(rock)


def add_sword(materials, position, tilt):
    pieces = []
    length, width, thickness = 3.3, 0.17, 0.045
    vertices = []
    for height, share in ((0, 1.0), (-length * 0.86, 0.82), (-length, 0.02)):
        vertices += [(-width * share, 0, height), (0, -thickness * share, height),
                     (width * share, 0, height), (0, thickness * share, height)]
    faces = [(ring * 4 + side, ring * 4 + (side + 1) % 4, ring * 4 + 4 + (side + 1) % 4, ring * 4 + 4 + side)
             for ring in range(2) for side in range(4)]
    pieces.append(add_mesh("Blade", vertices, faces, materials["steel"], False))
    guard = [(x, 0, 0.05 + 0.12 * abs(x) ** 2) for x in [step / 20 * 0.62 for step in range(-20, 21)]]
    pieces.append(add_tube("Guard", guard, [0.06 + 0.035 * abs(point[0]) for point in guard], materials["gold"]))
    grip = [(0, 0, 0.08 + step / 60 * 0.82) for step in range(61)]
    pieces.append(add_tube("Grip", grip, [0.062 + 0.012 * abs(math.sin(step * 0.5)) for step in range(61)], materials["horn"]))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=0.115, location=(0, 0, 0.98))
    bpy.context.object.data.materials.append(materials["gold"])
    bpy.ops.object.shade_smooth()
    pieces.append(bpy.context.object)
    pivot = bpy.data.objects.new("Sword", None)
    bpy.context.collection.objects.link(pivot)
    for piece in pieces:
        piece.parent = pivot
    pivot.location = position
    pivot.rotation_euler = tilt


def build_banner():
    materials = create_materials()
    helmet = add_helmet(materials)
    helmet.location = (2.45, 0, 0.12)
    helmet.rotation_euler = (math.radians(-7), math.radians(5), math.radians(-16))
    add_ground(materials["rock"])
    add_boulders(materials["rock"])
    add_sword(materials, (4.55, 0.9, 1.35), (math.radians(4), math.radians(11), math.radians(-24)))
    add_light((0.6, -5.0, 4.6), (2.75, 0, 0.6), 2.4, 420, (1.0, 0.88, 0.78))
    add_light((-2.6, 3.2, 3.6), (2.75, 0, 0.6), 3.0, 900, (0.35, 0.55, 1.0))
    add_light((7.6, 2.6, 1.4), (2.75, 0, 0.4), 3.0, 1250, (1.0, 0.34, 0.09))
    add_light((-5.0, 7.0, 1.6), (-2.0, 0, -1.6), 4.0, 260, (1.0, 0.32, 0.1))
    add_camera((0, -12.6, 0.7), (0, 0, 0.42), 48)


SCENES = {"icon": (build_icon, 1, 1), "banner": (build_banner, 1.7, 1)}


def parse_arguments():
    parser = argparse.ArgumentParser()
    parser.add_argument("--scene", choices=("icon", "banner"), required=True)
    parser.add_argument("--output", required=True)
    parser.add_argument("--size", type=int, default=1024)
    parser.add_argument("--samples", type=int, default=160)
    return parser.parse_args()


def main():
    arguments = parse_arguments()
    build, width, height = SCENES[arguments.scene]
    scene = prepare_scene(int(arguments.size * width), int(arguments.size * height), arguments.samples)
    build()
    scene.render.filepath = str(Path(arguments.output).resolve())
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
