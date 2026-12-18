import math

from pixel_canvas import dither, ramp

LIGHT = (-0.48, -0.62, 0.62)
LIGHT_LENGTH = math.sqrt(sum(component * component for component in LIGHT))
LIGHT_DIRECTION = tuple(component / LIGHT_LENGTH for component in LIGHT)


def lambert(normal_x, normal_y, normal_z):
    return normal_x * LIGHT_DIRECTION[0] + normal_y * LIGHT_DIRECTION[1] + normal_z * LIGHT_DIRECTION[2]


def sphere_ellipse(canvas, center_x, center_y, radius_x, radius_y, palette, base=2.4, strength=2.2, rim=0.0):
    for x in range(math.floor(center_x - radius_x), math.ceil(center_x + radius_x) + 1):
        for y in range(math.floor(center_y - radius_y), math.ceil(center_y + radius_y) + 1):
            normal_x = (x + 0.5 - center_x) / radius_x
            normal_y = (y + 0.5 - center_y) / radius_y
            distance = normal_x * normal_x + normal_y * normal_y
            if distance > 1:
                continue
            normal_z = math.sqrt(1 - distance)
            level = base + strength * (lambert(normal_x, normal_y, normal_z) - 0.35)
            if rim and distance > 0.82 and normal_x > 0.2:
                level += rim
            canvas.put(x, y, ramp(palette, dither(x, y, level)))


def inside_polygon(x, y, points):
    inside = False
    count = len(points)
    for index in range(count):
        first_x, first_y = points[index]
        second_x, second_y = points[(index + 1) % count]
        if (first_y > y) != (second_y > y):
            crossing = (second_x - first_x) * (y - first_y) / (second_y - first_y) + first_x
            if x < crossing:
                inside = not inside
    return inside


def polygon_region(points):
    left = math.floor(min(point[0] for point in points))
    right = math.ceil(max(point[0] for point in points))
    top = math.floor(min(point[1] for point in points))
    bottom = math.ceil(max(point[1] for point in points))
    cells = []
    for x in range(left, right + 1):
        for y in range(top, bottom + 1):
            if inside_polygon(x + 0.5, y + 0.5, points):
                cells.append((x, y))
    return cells, (left, top, right, bottom)


def shaded_polygon(canvas, points, palette, base=2.4, strength=1.8):
    cells, (left, top, right, bottom) = polygon_region(points)
    center_x = (left + right + 1) / 2
    center_y = (top + bottom + 1) / 2
    half_width = max(1, (right - left + 1) / 2)
    half_height = max(1, (bottom - top + 1) / 2)
    cell_set = set(cells)
    for x, y in cells:
        normal_x = max(-1, min(1, (x + 0.5 - center_x) / half_width))
        normal_y = max(-1, min(1, (y + 0.5 - center_y) / half_height))
        normal_z = math.sqrt(max(0.05, 1 - (normal_x * normal_x + normal_y * normal_y) * 0.6))
        level = base + strength * (lambert(normal_x * 0.8, normal_y * 0.8, normal_z) - 0.35)
        if (x - 1, y) not in cell_set or (x, y - 1) not in cell_set:
            level += 0.6
        if (x + 1, y) not in cell_set or (x, y + 1) not in cell_set:
            level -= 0.6
        canvas.put(x, y, ramp(palette, dither(x, y, level)))
    return cells


def line(canvas, start, end, color):
    steps = max(abs(end[0] - start[0]), abs(end[1] - start[1]), 1)
    for step in range(steps + 1):
        x = round(start[0] + (end[0] - start[0]) * step / steps)
        y = round(start[1] + (end[1] - start[1]) * step / steps)
        canvas.put(x, y, color)
