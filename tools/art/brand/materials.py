import bpy


def create_material(name):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    return material, material.node_tree.nodes, material.node_tree.links


def add_noise(nodes, links, scale, detail, stretch=(1, 1, 1)):
    coordinates = nodes.new("ShaderNodeTexCoord")
    mapping = nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = stretch
    noise = nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = scale
    noise.inputs["Detail"].default_value = detail
    links.new(coordinates.outputs["Object"], mapping.inputs["Vector"])
    links.new(mapping.outputs["Vector"], noise.inputs["Vector"])
    return noise.outputs["Fac"]


def add_ramp(nodes, links, source, stops):
    ramp = nodes.new("ShaderNodeValToRGB")
    elements = ramp.color_ramp.elements
    while len(elements) < len(stops):
        elements.new(0.5)
    for element, (position, color) in zip(elements, stops):
        element.position = position
        element.color = (*color, 1)
    links.new(source, ramp.inputs["Fac"])
    return ramp.outputs["Color"]


def mix_colors(nodes, links, factor, first, second):
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    links.new(factor, mix.inputs["Factor"])
    links.new(first, mix.inputs[6])
    links.new(second, mix.inputs[7])
    return mix.outputs[2]


def grey(value):
    return (value, value, value)


def create_metal(name, dark, light, worn, roughness, bump_strength):
    material, nodes, links = create_material(name)
    surface = nodes["Principled BSDF"]
    surface.inputs["Metallic"].default_value = 1
    grime = add_noise(nodes, links, 3.2, 10)
    scratches = add_noise(nodes, links, 11, 9, (1.6, 1.6, 1.0))
    dents = add_noise(nodes, links, 7, 3)
    base = add_ramp(nodes, links, grime, [(0.32, dark), (0.68, light)])
    edges = nodes.new("ShaderNodeNewGeometry").outputs["Pointiness"]
    edge_mask = add_ramp(nodes, links, edges, [(0.505, grey(0)), (0.56, grey(1))])
    bright = nodes.new("ShaderNodeRGB")
    bright.outputs[0].default_value = (*worn, 1)
    color = mix_colors(nodes, links, edge_mask, base, bright.outputs[0])
    links.new(color, surface.inputs["Base Color"])
    links.new(
        add_ramp(nodes, links, scratches, [(0.3, grey(roughness[1])), (0.7, grey(roughness[0]))]),
        surface.inputs["Roughness"])
    coarse = nodes.new("ShaderNodeBump")
    coarse.inputs["Strength"].default_value = bump_strength
    coarse.inputs["Distance"].default_value = 0.05
    links.new(dents, coarse.inputs["Height"])
    fine = nodes.new("ShaderNodeBump")
    fine.inputs["Strength"].default_value = bump_strength * 0.5
    fine.inputs["Distance"].default_value = 0.01
    links.new(scratches, fine.inputs["Height"])
    links.new(coarse.outputs["Normal"], fine.inputs["Normal"])
    links.new(fine.outputs["Normal"], surface.inputs["Normal"])
    return material


def create_horn():
    material, nodes, links = create_material("Horn")
    surface = nodes["Principled BSDF"]
    position = nodes.new("ShaderNodeNewGeometry").outputs["Position"]
    axes = nodes.new("ShaderNodeSeparateXYZ")
    links.new(position, axes.inputs["Vector"])
    height = nodes.new("ShaderNodeMapRange")
    height.inputs["From Min"].default_value = 0.4
    height.inputs["From Max"].default_value = 1.85
    links.new(axes.outputs["Z"], height.inputs["Value"])
    base = add_ramp(
        nodes, links, height.outputs["Result"],
        [(0.0, (0.035, 0.022, 0.016)), (0.45, (0.13, 0.082, 0.05)), (1.0, (0.62, 0.5, 0.35))])
    links.new(base, surface.inputs["Base Color"])
    surface.inputs["Roughness"].default_value = 0.42
    grain = nodes.new("ShaderNodeBump")
    grain.inputs["Strength"].default_value = 0.5
    grain.inputs["Distance"].default_value = 0.03
    links.new(add_noise(nodes, links, 14, 8), grain.inputs["Height"])
    links.new(grain.outputs["Normal"], surface.inputs["Normal"])
    return material


def create_light(name, color, strength):
    material, nodes, links = create_material(name)
    nodes.clear()
    emission = nodes.new("ShaderNodeEmission")
    emission.inputs["Color"].default_value = (*color, 1)
    emission.inputs["Strength"].default_value = strength
    output = nodes.new("ShaderNodeOutputMaterial")
    links.new(emission.outputs[0], output.inputs["Surface"])
    return material


def create_void():
    material, nodes, _ = create_material("Void")
    surface = nodes["Principled BSDF"]
    surface.inputs["Base Color"].default_value = (0.003, 0.002, 0.002, 1)
    surface.inputs["Roughness"].default_value = 1
    surface.inputs["Specular IOR Level"].default_value = 0
    return material


def create_rock():
    material, nodes, links = create_material("Rock")
    surface = nodes["Principled BSDF"]
    color = add_ramp(
        nodes, links, add_noise(nodes, links, 2.4, 12), [(0.35, (0.008, 0.007, 0.009)), (0.7, (0.045, 0.038, 0.04))])
    links.new(color, surface.inputs["Base Color"])
    surface.inputs["Roughness"].default_value = 0.82
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.8
    bump.inputs["Distance"].default_value = 0.08
    links.new(add_noise(nodes, links, 9, 14), bump.inputs["Height"])
    links.new(bump.outputs["Normal"], surface.inputs["Normal"])
    return material


def create_materials():
    return {
        "steel": create_metal("Steel", (0.085, 0.088, 0.1), (0.25, 0.255, 0.28), (0.62, 0.62, 0.65), (0.24, 0.5), 0.32),
        "gold": create_metal("Gold", (0.24, 0.115, 0.03), (0.66, 0.38, 0.12), (1.0, 0.72, 0.32), (0.2, 0.42), 0.2),
        "horn": create_horn(),
        "ember": create_light("Ember", (1.0, 0.17, 0.012), 2.6),
        "rune": create_light("Rune", (0.05, 0.42, 1.0), 2.2),
        "void": create_void(),
        "rock": create_rock(),
    }
