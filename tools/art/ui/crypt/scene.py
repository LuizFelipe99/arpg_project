import math

import bpy
from mathutils import Vector

UNITS_PER_POINT = 0.1
ORIGIN = (0.0, 0.0)


def to_world(x, y, height=0.0):
    return Vector(((x - ORIGIN[0]) * UNITS_PER_POINT, (ORIGIN[1] - y) * UNITS_PER_POINT, height))


def add_sun(direction, energy, color, softness):
    light = bpy.data.lights.new("Sun", "SUN")
    light.energy = energy
    light.color = color
    light.angle = math.radians(softness)
    sun = bpy.data.objects.new("Sun", light)
    sun.rotation_euler = (-Vector(direction)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(sun)


def add_torch(position, energy):
    light = bpy.data.lights.new("Torch", "POINT")
    light.energy = energy
    light.color = (1, 0.34, 0.1)
    light.shadow_soft_size = 1
    torch = bpy.data.objects.new("Torch", light)
    torch.location = position
    bpy.context.collection.objects.link(torch)


def dim_lights(share):
    for light in bpy.data.lights:
        light.energy *= share


def create_world():
    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    nodes, links = world.node_tree.nodes, world.node_tree.links
    coordinates = nodes.new("ShaderNodeTexCoord")
    axes = nodes.new("ShaderNodeSeparateXYZ")
    links.new(coordinates.outputs["Generated"], axes.inputs[0])
    height = nodes.new("ShaderNodeMapRange")
    height.inputs["From Min"].default_value = -1
    links.new(axes.outputs["Y"], height.inputs["Value"])
    ramp = nodes.new("ShaderNodeValToRGB")
    links.new(height.outputs[0], ramp.inputs[0])
    ramp.color_ramp.elements[0].color = (0.05, 0.018, 0.012, 1)
    ramp.color_ramp.elements[1].color = (0.32, 0.36, 0.46, 1)
    ramp.color_ramp.elements.new(0.62).color = (0.06, 0.06, 0.08, 1)
    background = nodes["Background"]
    links.new(ramp.outputs[0], background.inputs["Color"])
    background.inputs["Strength"].default_value = 0.55
    return world


def add_camera(widest_side):
    camera = bpy.data.cameras.new("Camera")
    camera.type = "ORTHO"
    camera.ortho_scale = widest_side * UNITS_PER_POINT
    holder = bpy.data.objects.new("Camera", camera)
    holder.location = (0, 0, 30)
    bpy.context.collection.objects.link(holder)
    bpy.context.scene.camera = holder


def prepare_scene(width, height, density, samples):
    global ORIGIN
    ORIGIN = (width / 2, height / 2)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.preferences.addon_enable(module="cycles")
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.resolution_x = round(width * density)
    scene.render.resolution_y = round(height * density)
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.world = create_world()
    add_camera(max(width, height))
    add_sun((-0.7, 1.1, 0.85), 4.8, (1, 0.93, 0.86), 8)
    add_sun((0.9, -0.7, 0.7), 1.1, (1, 0.35, 0.14), 20)


def render_to(path):
    bpy.context.scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
