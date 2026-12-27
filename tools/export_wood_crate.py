"""Build the 2 m wooden storage crate with a framed carcass and recessed boards.

The survival packs only include the strapped 1 m crate. This mesh follows
the reference chest: a darker frame, boards in several timber tones, iron
corners and a front latch. Wood faces use the same Animpic wood maps as the
cabin and the wooden barrel; iron stays on the Construction metal patch.
Iron plates sit just outside the wood so the two materials never share a face.
"""
from pathlib import Path
import shutil

import bpy
from mathutils import Matrix, Vector


root = Path(__file__).resolve().parents[1]
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival"
preview = root / "Game" / "Logs" / "crates"
wood_src = out / "Wood.png"
hoop_src = out / "Construction.png"
if not hoop_src.exists():
    hoop_src = root / "assets" / "extracted" / "Collection3" / "POLY_SurvivalConstructionKit_Unity" / "MainTexture.png"

# Native size is the in-game size: 2 m wide, 1 m deep, just under a metre tall.
WIDTH = 2.00
DEPTH = 1.00
HEIGHT = 0.90
GRAIN = 0.82
FRAME, BOARD_A, BOARD_B, BOARD_C, IRON = 0, 1, 2, 3, 4
BOARDS = (BOARD_A, BOARD_B, BOARD_C)
HOOP_UV = (0.749, 0.608)

FOOT = 0.042
POST = 0.074
RAIL = 0.056
FRAME_T = 0.040
RECESS = 0.024
PLANK = 0.028
GAP = 0.014
LID = 0.050
IRON_T = 0.015
IRON_ARM = 0.17
IRON_H = 0.118
IRON_GAP = 0.004
RIVET = 0.018

CRATE = {"name": "SM_Wood_Crate", "long": "vertical", "stile": True, "salt": 0.0}
WOOD_TINTS = (
    (0.60, 0.39, 0.24, 1),
    (0.66, 0.46, 0.29, 1),
    (0.70, 0.48, 0.30, 1),
    (0.59, 0.39, 0.26, 1),
)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def add_face(verts, faces, uvs, mats, points, face_uvs, material):
    start = len(verts)
    verts.extend(points)
    faces.append(tuple(range(start, start + len(points))))
    uvs.append(face_uvs)
    mats.append(material)


def hoop_uvs(count):
    u, v = HOOP_UV
    offsets = ((-0.004, -0.004), (0.004, -0.004), (0.004, 0.004), (-0.004, 0.004))
    return tuple((u + offsets[i % 4][0], v + offsets[i % 4][1]) for i in range(count))


def face_normal(points):
    ax, ay, az = points[0]
    bx, by, bz = points[1]
    cx, cy, cz = points[2]
    ux, uy, uz = bx - ax, by - ay, bz - az
    vx, vy, vz = cx - ax, cy - ay, cz - az
    return (uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx)


def wood_uvs(points, grain_axis, salt):
    # Grain follows the plank. End faces and chamfers still need two axes,
    # otherwise the wood map and normals collapse to a single streak.
    ranges = [max(p[axis] for p in points) - min(p[axis] for p in points) for axis in range(3)]
    along = grain_axis if ranges[grain_axis] > 1e-5 else max(range(3), key=lambda axis: ranges[axis])
    others = [axis for axis in range(3) if axis != along]
    across = others[0] if ranges[others[0]] >= ranges[others[1]] else others[1]
    return tuple((point[along] * GRAIN, point[across] * GRAIN + salt) for point in points)


def facing_out(points, center):
    nx, ny, nz = face_normal(points)
    mx = sum(p[0] for p in points) / len(points) - center[0]
    my = sum(p[1] for p in points) / len(points) - center[1]
    mz = sum(p[2] for p in points) / len(points) - center[2]
    if nx * mx + ny * my + nz * mz < 0:
        return tuple(reversed(points))
    return tuple(points)


def board_mat(index, salt):
    return BOARDS[(index + int(salt * 5)) % len(BOARDS)]


class Mesh:
    def __init__(self):
        self.verts, self.faces, self.uvs, self.mats = [], [], [], []

    def face(self, points, material, grain_axis=0, salt=0.0):
        uvs = hoop_uvs(len(points)) if material == IRON else wood_uvs(points, grain_axis, salt)
        add_face(self.verts, self.faces, self.uvs, self.mats, points, uvs, material)

    def box(self, x0, x1, y0, y1, z0, z1, material=FRAME, grain_axis=0, salt=0.0):
        if x1 < x0:
            x0, x1 = x1, x0
        if y1 < y0:
            y0, y1 = y1, y0
        if z1 < z0:
            z0, z1 = z1, z0
        p = {
            "lbf": (x0, y0, z0),
            "rbf": (x1, y0, z0),
            "rbb": (x1, y1, z0),
            "lbb": (x0, y1, z0),
            "ltf": (x0, y0, z1),
            "rtf": (x1, y0, z1),
            "rtb": (x1, y1, z1),
            "ltb": (x0, y1, z1),
        }
        faces = (
            (p["lbf"], p["lbb"], p["rbb"], p["rbf"]),
            (p["ltf"], p["rtf"], p["rtb"], p["ltb"]),
            (p["lbf"], p["rbf"], p["rtf"], p["ltf"]),
            (p["rbb"], p["lbb"], p["ltb"], p["rtb"]),
            (p["lbb"], p["lbf"], p["ltf"], p["ltb"]),
            (p["rbf"], p["rbb"], p["rtb"], p["rtf"]),
        )
        for points in faces:
            self.face(points, material, grain_axis, salt)

    def bevel_box(self, x0, x1, y0, y1, z0, z1, material=FRAME, grain_axis=0, salt=0.0):
        if x1 < x0:
            x0, x1 = x1, x0
        if y1 < y0:
            y0, y1 = y1, y0
        if z1 < z0:
            z0, z1 = z1, z0
        sx, sy, sz = x1 - x0, y1 - y0, z1 - z0
        # Match the cabin planks: a short chamfer so board edges catch the light.
        bevel = min(0.016, sx * 0.22, sy * 0.22, sz * 0.22)
        if bevel < 0.0015:
            self.box(x0, x1, y0, y1, z0, z1, material, grain_axis, salt)
            return
        cx, cy, cz = (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2
        hx, hy, hz = sx / 2, sy / 2, sz / 2
        ix, iy, iz = hx - bevel, hy - bevel, hz - bevel
        center = (cx, cy, cz)

        def p(x, y, z):
            return (cx + x, cy + y, cz + z)

        faces = (
            (p(-ix, -iy, hz), p(ix, -iy, hz), p(ix, iy, hz), p(-ix, iy, hz)),
            (p(-ix, iy, -hz), p(ix, iy, -hz), p(ix, -iy, -hz), p(-ix, -iy, -hz)),
            (p(-ix, -hy, -iz), p(ix, -hy, -iz), p(ix, -hy, iz), p(-ix, -hy, iz)),
            (p(ix, hy, -iz), p(-ix, hy, -iz), p(-ix, hy, iz), p(ix, hy, iz)),
            (p(-hx, iy, -iz), p(-hx, -iy, -iz), p(-hx, -iy, iz), p(-hx, iy, iz)),
            (p(hx, -iy, -iz), p(hx, iy, -iz), p(hx, iy, iz), p(hx, -iy, iz)),
            (p(-ix, -iy, hz), p(-ix, -hy, iz), p(ix, -hy, iz), p(ix, -iy, hz)),
            (p(ix, iy, hz), p(ix, hy, iz), p(-ix, hy, iz), p(-ix, iy, hz)),
            (p(-ix, iy, hz), p(-hx, iy, iz), p(-hx, -iy, iz), p(-ix, -iy, hz)),
            (p(ix, -iy, hz), p(hx, -iy, iz), p(hx, iy, iz), p(ix, iy, hz)),
            (p(-ix, -iy, -hz), p(ix, -iy, -hz), p(ix, -hy, -iz), p(-ix, -hy, -iz)),
            (p(ix, iy, -hz), p(-ix, iy, -hz), p(-ix, hy, -iz), p(ix, hy, -iz)),
            (p(-hx, iy, -iz), p(-ix, iy, -hz), p(-ix, -iy, -hz), p(-hx, -iy, -iz)),
            (p(hx, -iy, -iz), p(ix, -iy, -hz), p(ix, iy, -hz), p(hx, iy, -iz)),
            (p(-hx, -iy, -iz), p(-ix, -hy, -iz), p(-ix, -hy, iz), p(-hx, -iy, iz)),
            (p(ix, -hy, -iz), p(hx, -iy, -iz), p(hx, -iy, iz), p(ix, -hy, iz)),
            (p(-ix, hy, -iz), p(-hx, iy, -iz), p(-hx, iy, iz), p(-ix, hy, iz)),
            (p(hx, iy, -iz), p(ix, hy, -iz), p(ix, hy, iz), p(hx, iy, iz)),
        )
        corners = (
            (p(-ix, -iy, hz), p(-ix, -hy, iz), p(-hx, -iy, iz)),
            (p(-ix, iy, hz), p(-hx, iy, iz), p(-ix, hy, iz)),
            (p(ix, -iy, hz), p(hx, -iy, iz), p(ix, -hy, iz)),
            (p(ix, iy, hz), p(ix, hy, iz), p(hx, iy, iz)),
            (p(-ix, -iy, -hz), p(-hx, -iy, -iz), p(-ix, -hy, -iz)),
            (p(-ix, iy, -hz), p(-ix, hy, -iz), p(-hx, iy, -iz)),
            (p(ix, -iy, -hz), p(ix, -hy, -iz), p(hx, -iy, -iz)),
            (p(ix, iy, -hz), p(hx, iy, -iz), p(ix, hy, -iz)),
        )
        for points in faces + corners:
            self.face(facing_out(points, center), material, grain_axis, salt)


def vertical_boards(mesh, x0, x1, y_outer, z0, z1, salt, count):
    y_inner = y_outer + (PLANK if y_outer < 0 else -PLANK)
    span = x1 - x0
    board = (span - GAP * (count - 1)) / count
    for i in range(count):
        a = x0 + i * (board + GAP)
        mesh.bevel_box(a, a + board, y_outer, y_inner, z0, z1, board_mat(i, salt), 2, salt + i * 0.17)


def vertical_boards_x(mesh, y0, y1, x_outer, z0, z1, salt, count):
    x_inner = x_outer + (PLANK if x_outer < 0 else -PLANK)
    span = y1 - y0
    board = (span - GAP * (count - 1)) / count
    for i in range(count):
        a = y0 + i * (board + GAP)
        mesh.bevel_box(x_outer, x_inner, a, a + board, z0, z1, board_mat(i, salt), 2, salt + i * 0.17)


def horizontal_boards(mesh, x0, x1, y_outer, z0, z1, salt, count):
    y_inner = y_outer + (PLANK if y_outer < 0 else -PLANK)
    span = z1 - z0
    board = (span - GAP * (count - 1)) / count
    for i in range(count):
        a = z0 + i * (board + GAP)
        mesh.bevel_box(x0, x1, y_outer, y_inner, a, a + board, board_mat(i, salt), 0, salt + i * 0.19)


def horizontal_boards_x(mesh, y0, y1, x_outer, z0, z1, salt, count):
    x_inner = x_outer + (PLANK if x_outer < 0 else -PLANK)
    span = z1 - z0
    board = (span - GAP * (count - 1)) / count
    for i in range(count):
        a = z0 + i * (board + GAP)
        mesh.bevel_box(x_outer, x_inner, y0, y1, a, a + board, board_mat(i, salt), 1, salt + i * 0.19)


def corner_iron(mesh, sx, sy, z0, z1, cap_z0, cap_z1):
    x = sx * WIDTH / 2
    y = sy * DEPTH / 2
    xi = x - sx * IRON_ARM
    yi = y - sy * IRON_ARM
    # Keep the inner iron face off the wood plane. Coplanar metal and timber flicker.
    x_in = x + sx * IRON_GAP
    y_in = y + sy * IRON_GAP
    xo = x_in + sx * IRON_T
    yo = y_in + sy * IRON_T
    mesh.box(min(xi, xo), max(xi, xo), min(y_in, yo), max(y_in, yo), z0, z1, IRON)
    mesh.box(min(x_in, xo), max(x_in, xo), min(yi, yo), max(yi, yo), z0, z1, IRON)
    mesh.box(min(xi, xo), max(xi, xo), min(yi, yo), max(yi, yo), cap_z0, cap_z1, IRON)
    # Two rivets keep the plate from reading as a flat sticker.
    rx = x - sx * 0.055
    ry = y - sy * 0.055
    rz = (z0 + z1) * 0.5
    mesh.box(rx - RIVET / 2, rx + RIVET / 2, min(yo, yo + sy * 0.006), max(yo, yo + sy * 0.006), rz - RIVET / 2, rz + RIVET / 2, IRON)
    mesh.box(min(xo, xo + sx * 0.006), max(xo, xo + sx * 0.006), ry - RIVET / 2, ry + RIVET / 2, rz - RIVET / 2, rz + RIVET / 2, IRON)


def latch(mesh, hy, lid_z0):
    front = -hy - IRON_GAP
    mesh.box(-0.42, 0.42, front - IRON_T, front, HEIGHT - 0.056, HEIGHT - 0.016, IRON)
    mesh.box(-0.078, 0.078, front - IRON_T - 0.010, front, lid_z0 - 0.082, lid_z0 + 0.040, IRON)
    mesh.box(-0.022, 0.022, front - IRON_T - 0.018, front - IRON_T, lid_z0 - 0.028, lid_z0 + 0.010, IRON)


def panel_span(start, end, stile):
    if not stile:
        return ((start, end),)
    mid = (start + end) / 2
    return ((start, mid - POST / 2), (mid + POST / 2, end))


def build(spec):
    mesh = Mesh()
    hx, hy = WIDTH / 2, DEPTH / 2
    salt = spec["salt"]
    lid_z0 = HEIGHT - LID
    body_z1 = lid_z0 - 0.006
    panel_z0 = FOOT + RAIL
    panel_z1 = body_z1 - RAIL
    long_y = hy - RECESS
    short_x = hx - RECESS

    # Dark carcass behind the boards so the gaps read as shadow.
    mesh.bevel_box(-hx + POST, hx - POST, -hy + POST, hy - POST, FOOT, body_z1, FRAME, 0, 0.41 + salt)

    for x in (-hx + 0.14, 0.0, hx - 0.14):
        mesh.bevel_box(x - 0.09, x + 0.09, -hy + 0.06, hy - 0.06, 0.0, FOOT + 0.004, FRAME, 1, 0.08 + x)

    # Proud frame: posts, rails and an optional centre stile.
    for sx in (-1, 1):
        for sy in (-1, 1):
            mesh.bevel_box(sx * hx - sx * POST, sx * hx, sy * hy - sy * POST, sy * hy, FOOT, HEIGHT, FRAME, 2, 0.2 + sx + sy)
    mesh.bevel_box(-hx, hx, -hy, -hy + FRAME_T, FOOT, FOOT + RAIL, FRAME, 0, 0.12)
    mesh.bevel_box(-hx, hx, hy - FRAME_T, hy, FOOT, FOOT + RAIL, FRAME, 0, 0.14)
    mesh.bevel_box(-hx, -hx + FRAME_T, -hy, hy, FOOT, FOOT + RAIL, FRAME, 1, 0.16)
    mesh.bevel_box(hx - FRAME_T, hx, -hy, hy, FOOT, FOOT + RAIL, FRAME, 1, 0.18)
    mesh.bevel_box(-hx, hx, -hy, -hy + FRAME_T, body_z1 - RAIL, body_z1, FRAME, 0, 0.22)
    mesh.bevel_box(-hx, hx, hy - FRAME_T, hy, body_z1 - RAIL, body_z1, FRAME, 0, 0.24)
    mesh.bevel_box(-hx, -hx + FRAME_T, -hy, hy, body_z1 - RAIL, body_z1, FRAME, 1, 0.26)
    mesh.bevel_box(hx - FRAME_T, hx, -hy, hy, body_z1 - RAIL, body_z1, FRAME, 1, 0.28)
    if spec["stile"]:
        mesh.bevel_box(-POST / 2, POST / 2, -hy, -hy + FRAME_T, panel_z0, panel_z1, FRAME, 2, 0.33)
        mesh.bevel_box(-POST / 2, POST / 2, hy - FRAME_T, hy, panel_z0, panel_z1, FRAME, 2, 0.35)

    long_count = 4 if spec["long"] == "vertical" else 4
    short_count = 4
    for y_outer, face_salt in ((-long_y, 0.05 + salt), (long_y, 0.55 + salt)):
        for i, (x0, x1) in enumerate(panel_span(-hx + POST, hx - POST, spec["stile"])):
            if spec["long"] == "vertical":
                count = 4 if spec["stile"] else 8
                vertical_boards(mesh, x0, x1, y_outer if y_outer < 0 else hy - RECESS, panel_z0, panel_z1, face_salt + i, count)
            else:
                horizontal_boards(mesh, x0, x1, y_outer if y_outer < 0 else hy - RECESS, panel_z0, panel_z1, face_salt + i, long_count)
    for x_outer, face_salt in ((-short_x, 1.05 + salt), (short_x, 1.55 + salt)):
        y0, y1 = -hy + POST, hy - POST
        if spec["long"] == "vertical":
            vertical_boards_x(mesh, y0, y1, x_outer if x_outer < 0 else hx - RECESS, panel_z0, panel_z1, face_salt, short_count)
        else:
            horizontal_boards_x(mesh, y0, y1, x_outer if x_outer < 0 else hx - RECESS, panel_z0, panel_z1, face_salt, short_count)

    # Lid rim stays proud; boards sit in the opening.
    mesh.bevel_box(-hx, hx, -hy, hy, lid_z0, lid_z0 + 0.012, FRAME, 0, 0.22 + salt)
    mesh.bevel_box(-hx, hx, -hy, -hy + 0.028, lid_z0, HEIGHT, FRAME, 0, 0.27)
    mesh.bevel_box(-hx, hx, hy - 0.028, hy, lid_z0, HEIGHT, FRAME, 0, 0.31)
    mesh.bevel_box(-hx, -hx + 0.028, -hy, hy, lid_z0, HEIGHT, FRAME, 1, 0.35)
    mesh.bevel_box(hx - 0.028, hx, -hy, hy, lid_z0, HEIGHT, FRAME, 1, 0.39)
    lid_count = 6
    lid_span = DEPTH - 0.056
    lid_board = (lid_span - GAP * (lid_count - 1)) / lid_count
    for i in range(lid_count):
        y0 = -hy + 0.028 + i * (lid_board + GAP)
        mesh.bevel_box(-hx + 0.028, hx - 0.028, y0, y0 + lid_board, HEIGHT - 0.022, HEIGHT - 0.006, board_mat(i, salt), 0, 0.6 + salt + i * 0.14)

    for sx in (-1, 1):
        for sy in (-1, 1):
            corner_iron(mesh, sx, sy, FOOT, FOOT + IRON_H, FOOT + IRON_GAP, FOOT + IRON_GAP + IRON_T)
            corner_iron(mesh, sx, sy, HEIGHT - IRON_H, HEIGHT + IRON_GAP, HEIGHT + IRON_GAP, HEIGHT + IRON_GAP + IRON_T)
    latch(mesh, hy, lid_z0)

    obj_mesh = bpy.data.meshes.new(spec["name"])
    obj_mesh.from_pydata(mesh.verts, [], mesh.faces)
    obj_mesh.update()
    obj_mesh.uv_layers.new(name="UVMap")
    layer = obj_mesh.uv_layers.active.data
    for poly, face_uvs, material in zip(obj_mesh.polygons, mesh.uvs, mesh.mats):
        poly.material_index = material
        poly.use_smooth = False
        for loop, uv in zip(poly.loop_indices, face_uvs):
            layer[loop].uv = uv
    for name in ("Frame", "BoardA", "BoardB", "BoardC", "Iron"):
        obj_mesh.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name))
    obj = bpy.data.objects.new(spec["name"], obj_mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def bounds(obj):
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    lo = Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    hi = Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    return lo, hi


def bake(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    lo, hi = bounds(obj)
    obj.data.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)))
    obj.location = (0, 0, 0)
    obj.data.name = obj.name
    used = {poly.material_index for poly in obj.data.polygons}
    if used != {FRAME, BOARD_A, BOARD_B, BOARD_C, IRON}:
        raise SystemExit(f"{obj.name} is missing a material: {sorted(used)}")
    print(
        obj.name,
        tuple(round(v, 3) for v in (bounds(obj)[1] - bounds(obj)[0])),
        "faces",
        len(obj.data.polygons),
        "mats",
        len(obj.data.materials),
    )
    return obj


def image_node(nodes, path, closest=False):
    image = nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(str(path), check_existing=True)
    if closest:
        image.interpolation = "Closest"
    return image


def set_materials(obj, materials):
    indices = [poly.material_index for poly in obj.data.polygons]
    obj.data.materials.clear()
    for material in materials:
        obj.data.materials.append(material)
    for poly, material in zip(obj.data.polygons, indices):
        poly.material_index = material


def wood_preview(name, tint):
    wood = bpy.data.materials.new(name)
    nodes = wood.node_tree.nodes
    links = wood.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    image = image_node(nodes, wood_src)
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1
    mix.inputs["B"].default_value = tint
    links.new(image.outputs["Color"], mix.inputs["A"])
    links.new(mix.outputs["Result"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    return wood


def paint_preview(obj):
    woods = [wood_preview(f"{obj.name}-{i}", tint) for i, tint in enumerate(WOOD_TINTS)]
    iron = bpy.data.materials.new(f"{obj.name}-Iron")
    nodes = iron.node_tree.nodes
    links = iron.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    shader.inputs["Base Color"].default_value = (0.28, 0.29, 0.31, 1)
    shader.inputs["Metallic"].default_value = 0.65
    shader.inputs["Roughness"].default_value = 0.45
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    set_materials(obj, (*woods, iron))


def render(obj):
    preview.mkdir(parents=True, exist_ok=True)
    for other in bpy.context.scene.objects:
        if other.type == "MESH":
            other.hide_render = other != obj
    paint_preview(obj)
    lo, hi = bounds(obj)
    center = (lo + hi) / 2
    size = max((hi - lo).x, (hi - lo).y, (hi - lo).z, 0.4)
    cam_data = bpy.data.cameras.new("Thumb")
    cam_data.lens = 50
    cam = bpy.data.objects.new("Thumb", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    bpy.context.scene.camera = cam
    direction = Vector((1.15, -1.45, 0.95)).normalized()
    cam.location = center + direction * size * 2.35
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    light_data = bpy.data.lights.new("Key", "SUN")
    light_data.energy = 3.2
    light = bpy.data.objects.new("Key", light_data)
    light.rotation_euler = (0.7, 0.2, 0.6)
    bpy.context.scene.collection.objects.link(light)
    fill_data = bpy.data.lights.new("Fill", "SUN")
    fill_data.energy = 0.8
    fill = bpy.data.objects.new("Fill", fill_data)
    fill.rotation_euler = (0.4, -0.8, -2.2)
    bpy.context.scene.collection.objects.link(fill)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 640
    scene.render.resolution_y = 480
    scene.render.film_transparent = True
    scene.render.filepath = str(preview / f"{obj.name}.png")
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    bpy.ops.render.render(write_still=True)
    for extra in (cam, light, fill):
        bpy.data.objects.remove(extra, do_unlink=True)


def export(objects):
    out.mkdir(parents=True, exist_ok=True)
    shutil.copy2(hoop_src, out / "WoodCrate.png")
    names = ("Frame", "BoardA", "BoardB", "BoardC", "Iron")
    materials = [bpy.data.materials.get(name) or bpy.data.materials.new(name) for name in names]
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        set_materials(obj, materials)
        counts = {}
        for poly in obj.data.polygons:
            counts[poly.material_index] = counts.get(poly.material_index, 0) + 1
        if counts.get(IRON, 0) == 0:
            raise SystemExit(f"{obj.name} export lost the iron faces")
        print(obj.name, "material faces", counts)
        uv = obj.data.uv_layers.active.data
        collapsed = 0
        for poly in obj.data.polygons:
            if poly.material_index == IRON:
                continue
            coords = [uv[i].uv for i in poly.loop_indices]
            us = [c.x for c in coords]
            vs = [c.y for c in coords]
            if max(us) - min(us) < 1e-4 or max(vs) - min(vs) < 1e-4:
                collapsed += 1
        if collapsed:
            raise SystemExit(f"{obj.name} has {collapsed} wood faces without board UVs")
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=str(out / "WoodCrate.fbx"),
        use_selection=True,
        object_types={"MESH"},
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_anim=False,
        add_leaf_bones=False,
        use_custom_props=False,
        path_mode="COPY",
        embed_textures=False,
    )
    print("exported", out / "WoodCrate.fbx")


clear()
crate = bake(build(CRATE))
render(crate)
export([crate])
