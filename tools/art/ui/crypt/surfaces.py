import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "brand"))

from materials import add_noise, add_ramp, create_light, create_material, create_metal, create_void, grey


def create_worn(name, color_stops, noise_scale, noise_detail, edge_stops, roughness):
    material, nodes, links = create_material(name)
    surface = nodes["Principled BSDF"]
    base = add_ramp(nodes, links, add_noise(nodes, links, noise_scale, noise_detail), color_stops)
    edges = nodes.new("ShaderNodeNewGeometry").outputs["Pointiness"]
    wear = add_ramp(nodes, links, edges, [(position, grey(value)) for position, value in edge_stops])
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1
    links.new(base, mix.inputs[6])
    links.new(wear, mix.inputs[7])
    links.new(mix.outputs[2], surface.inputs["Base Color"])
    surface.inputs["Roughness"].default_value = roughness
    return material


def create_enamel(name, color, glow=0.0, roughness=0.28):
    material, nodes, links = create_material(name)
    surface = nodes["Principled BSDF"]
    shadow = tuple(channel * 0.6 for channel in color)
    base = add_ramp(nodes, links, add_noise(nodes, links, 0.5, 3), [(0.3, shadow), (0.7, color)])
    links.new(base, surface.inputs["Base Color"])
    surface.inputs["Roughness"].default_value = roughness
    surface.inputs["Coat Weight"].default_value = 0.4
    surface.inputs["Emission Color"].default_value = (*color, 1)
    surface.inputs["Emission Strength"].default_value = glow
    return material


def create_ruby(name, color):
    material, nodes, _ = create_material(name)
    surface = nodes["Principled BSDF"]
    surface.inputs["Base Color"].default_value = (*color, 1)
    surface.inputs["Roughness"].default_value = 0.08
    surface.inputs["Emission Color"].default_value = (1, 0.08, 0.02, 1)
    surface.inputs["Emission Strength"].default_value = 0.06
    return material


def create_surfaces():
    return {
        "stone": create_worn(
            "Stone", [(0.3, (0.022, 0.023, 0.032)), (0.7, (0.075, 0.075, 0.098))], 0.35, 3,
            [(0.45, 0.12), (0.5, 0.85), (0.55, 3.2)], 0.5),
        "bone": create_worn(
            "Bone", [(0.3, (0.26, 0.17, 0.095)), (0.7, (0.56, 0.44, 0.28))], 0.9, 4,
            [(0.45, 0.05), (0.495, 0.7), (0.55, 1.5)], 0.45),
        "horn": create_worn(
            "Horn", [(0.3, (0.05, 0.03, 0.02)), (0.7, (0.2, 0.13, 0.08))], 1.2, 5, [(0.0, 1.0), (1.0, 1.0)], 0.35),
        "iron": create_metal(
            "Iron", (0.055, 0.056, 0.068), (0.13, 0.132, 0.155), (0.42, 0.4, 0.4), (0.3, 0.4), 0.0),
        "dark_iron": create_metal(
            "DarkIron", (0.02, 0.02, 0.026), (0.06, 0.058, 0.072), (0.3, 0.28, 0.3), (0.34, 0.44), 0.0),
        "gold": create_metal("Gold", (0.25, 0.12, 0.03), (0.78, 0.46, 0.15), (1.0, 0.74, 0.36), (0.2, 0.3), 0.0),
        "ruby": create_ruby("Ruby", (0.3, 0.006, 0.006)),
        "ember": create_light("Ember", (1, 0.17, 0.012), 5.0),
        "void": create_void(),
    }
