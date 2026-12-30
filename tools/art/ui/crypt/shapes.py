import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector, noise

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "brand"))

from helmet import add_mesh, add_tube, smooth_path
from scene import to_world


def link_mesh(name, editable, material):
    mesh = bpy.data.meshes.new(name)
    editable.to_mesh(mesh)
    editable.free()
    mesh.materials.append(material)
    created = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(created)
    return created


def chisel(position, seed, roughness, chip, height):
    sample = position * 0.9 + Vector((seed * 7.3, seed * 3.1, 0))
    nearest, second = noise.voronoi(sample * 1.15)[0][:2]
    top_share = max(0, position.z / height)
    offset = noise.noise_vector(sample) * roughness * 1.1
    offset.z += ((second - nearest) * chip - 0.12 + noise.noise(sample * 3) * 0.05) * top_share
    return offset


def add_stone(left, top, right, bottom, height, material, seed, roughness=0.1, bevel=0.16, chip=0.42):
    editable = bmesh.new()
    bmesh.ops.create_cube(editable, size=1)
    start, end = to_world(left, top), to_world(right, bottom)
    width, depth = abs(end.x - start.x), abs(start.y - end.y)
    for vertex in editable.verts:
        vertex.co = Vector((vertex.co.x * width, vertex.co.y * depth, (vertex.co.z + 0.5) * height))
    bmesh.ops.bevel(editable, geom=editable.edges[:], offset=bevel, segments=3, profile=0.6, affect="EDGES")
    long_edges = [edge for edge in editable.edges if edge.calc_length() > 0.35]
    bmesh.ops.subdivide_edges(editable, edges=long_edges, cuts=7, use_grid_fill=True)
    stone = link_mesh("Stone", editable, material)
    stone.location = ((start.x + end.x) / 2, (start.y + end.y) / 2, 0)
    for vertex in stone.data.vertices:
        vertex.co += chisel(vertex.co.copy(), seed, roughness, chip, height)
    remesh = stone.modifiers.new("Remesh", "REMESH")
    remesh.mode = "VOXEL"
    remesh.voxel_size = 0.055
    remesh.use_smooth_shade = True
    stone.modifiers.new("Smooth", "SMOOTH").iterations = 4


def add_plate(outline, bottom, top, material, bevel=0.12):
    editable = bmesh.new()
    face = editable.faces.new([editable.verts.new(to_world(x, y, bottom)) for x, y in outline])
    editable.normal_update()
    if face.normal.z < 0:
        face.normal_flip()
    extruded = bmesh.ops.extrude_face_region(editable, geom=[face])
    raised = [element for element in extruded["geom"] if isinstance(element, bmesh.types.BMVert)]
    bmesh.ops.translate(editable, verts=raised, vec=(0, 0, top - bottom))
    plate = link_mesh("Plate", editable, material)
    edges = plate.modifiers.new("Bevel", "BEVEL")
    edges.width = bevel
    edges.segments = 4
    edges.limit_method = "ANGLE"


def add_wire(points, radius, material, height):
    curve = bpy.data.curves.new("Wire", "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 6
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    spline.use_cyclic_u = True
    for vertex, (x, y) in zip(spline.points, points):
        vertex.co = (*to_world(x, y, height), 1)
    curve.materials.append(material)
    wire = bpy.data.objects.new("Wire", curve)
    bpy.context.collection.objects.link(wire)


def add_horn(points, radius, material):
    path = smooth_path([tuple(to_world(*point)) for point in points], 90)
    radii = []
    for step in range(90):
        share = step / 89
        ridge = 1 + 0.06 * (1 - share) * abs(math.sin(step * 0.55))
        radii.append(max(0.01, radius * (1 - share) ** 0.75 * ridge))
    add_tube("Horn", [tuple(point) for point in path], radii, material, 20)


def add_ball(position, radius, material, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=radius, location=position)
    ball = bpy.context.object
    ball.scale = scale
    ball.data.materials.append(material)
    bpy.ops.object.shade_smooth()


def add_ring(x, y, height, radius, thickness, material):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=radius, minor_radius=thickness, major_segments=96, minor_segments=18,
        location=to_world(x, y, height))
    bpy.context.object.data.materials.append(material)
    bpy.ops.object.shade_smooth()


def add_gem(x, y, height, radius, stone, setting):
    center = to_world(x, y, height)
    vertices, faces = [], []
    for spread, rise in ((1, 0), (1, 0.16), (0.5, 0.62)):
        for corner in range(8):
            angle = math.pi / 4 * corner + math.pi / 8
            vertices.append(center + Vector((
                radius * spread * math.cos(angle), radius * spread * math.sin(angle), radius * rise)))
    for ring in (0, 1):
        for corner in range(8):
            following = (corner + 1) % 8
            base, above = ring * 8, ring * 8 + 8
            faces.append((base + corner, base + following, above + following, above + corner))
    faces.append(tuple(range(16, 24)))
    add_mesh("Gem", vertices, faces, stone, False)
    add_ring(x, y, height + 0.05, radius * 1.08, 0.14 * radius + 0.03, setting)


def cut_rectangle(center_x, center_y, width, height, cut):
    half_width, half_height = width / 2, height / 2
    corners = [
        (-half_width + cut, -half_height), (half_width - cut, -half_height),
        (half_width, -half_height + cut), (half_width, half_height - cut),
        (half_width - cut, half_height), (-half_width + cut, half_height),
        (-half_width, half_height - cut), (-half_width, -half_height + cut)]
    return [(center_x + x, center_y + y) for x, y in corners]


def circle(center_x, center_y, radius, count=64):
    turns = [math.tau * step / count for step in range(count)]
    return [(center_x + radius * math.cos(turn), center_y + radius * math.sin(turn)) for turn in turns]


def shrink(outline, center_x, center_y, share):
    return [(center_x + (x - center_x) * share, center_y + (y - center_y) * share) for x, y in outline]


def trace(outline, steps=10):
    points = []
    for index, (x, y) in enumerate(outline):
        next_x, next_y = outline[(index + 1) % len(outline)]
        points += [(x + (next_x - x) * step / steps, y + (next_y - y) * step / steps) for step in range(steps)]
    return points

