"""Build a wooden workbench in the same plank and iron style as the crate.

The survival packs only include the grey workshop benches. This mesh follows
the storage crate: a darker frame, boards in several timber tones, chamfered
edges and iron corners. Wood faces use the same Animpic wood maps as the
cabin, crate and barrel; iron stays on the Construction metal patch.
Iron plates sit just outside the wood so the two materials never share a face.
"""
from pathlib import Path
import shutil

import bpy
from mathutils import Matrix, Vector


root = Path(__file__).resolve().parents[1]
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival"
preview = root / "Game" / "Logs" / "workbench"
wood_src = out / "Wood.png"
hoop_src = out / "Construction.png"
if not hoop_src.exists():
    hoop_src = root / "assets" / "extracted" / "Collection3" / "POLY_SurvivalConstructionKit_Unity" / "MainTexture.png"

# Native size stays near the former bench: about 2 m wide and a metre deep.
WIDTH = 2.00
DEPTH = 0.88
TOP = 0.90
HEIGHT = 1.46
GRAIN = 0.82
FRAME, BOARD_A, BOARD_B, BOARD_C, IRON = 0, 1, 2, 3, 4
BOARDS = (BOARD_A, BOARD_B, BOARD_C)
HOOP_UV = (0.749, 0.608)

LEG = 0.080
INSET = 0.022
TOP_T = 0.054
RIM = 0.028
APRON = 0.076
SHELF_Z = 0.168
SHELF_T = 0.034
PLANK = 0.026
GAP = 0.012
BACK_T = 0.056
POST = 0.070
IRON_T = 0.015
IRON_ARM = 0.15
IRON_H = 0.108
IRON_GAP = 0.004
RIVET = 0.018
BACK_ARM = 0.11
CAB_Z0 = 0.078
DOOR_T = 0.028
SHELF_UP = 1.18
SHELF_D = 0.24
SHELF_UP_T = 0.032

BENCH = {"name": "SM_Wood_Workbench", "salt": 0.0}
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


def cabinet_door(mesh, x0, x1, y_outer, z0, z1, salt, hinge_left):
    y_inner = y_outer + DOOR_T
    mesh.bevel_box(x0, x1, y_outer, y_inner, z0, z1, FRAME, 2, salt)
    inset = 0.018
    count = 3
    span = (x1 - x0) - 2 * inset
    board = (span - GAP * (count - 1)) / count
    for i in range(count):
        a = x0 + inset + i * (board + GAP)
        mesh.bevel_box(a, a + board, y_outer - 0.004, y_outer + 0.010, z0 + inset, z1 - inset, board_mat(i, salt), 2, salt + 0.2 + i * 0.15)
    hx = x0 + 0.028 if hinge_left else x1 - 0.028
    for hz in (z0 + 0.07, z1 - 0.07):
        mesh.box(hx - 0.016, hx + 0.016, y_outer - IRON_T - IRON_GAP, y_outer - IRON_GAP, hz - 0.028, hz + 0.028, IRON)
    grip = x1 - 0.055 if hinge_left else x0 + 0.055
    mesh.box(grip - 0.012, grip + 0.012, y_outer - IRON_T - IRON_GAP, y_outer - IRON_GAP, (z0 + z1) * 0.5 - 0.045, (z0 + z1) * 0.5 + 0.045, IRON)


def top_shelf(mesh, hx, back_front, salt):
    x0, x1 = -hx + POST + 0.01, hx - POST - 0.01
    y1 = back_front + 0.006
    y0 = y1 - SHELF_D
    mesh.bevel_box(x0, x1, y0, y1, SHELF_UP, SHELF_UP + SHELF_UP_T, FRAME, 0, 0.71 + salt)
    mesh.bevel_box(x0, x1, y0, y0 + 0.018, SHELF_UP + SHELF_UP_T, SHELF_UP + SHELF_UP_T + 0.028, FRAME, 0, 0.73)
    count = 4
    span = (x1 - x0) - 0.02
    board = (span - GAP * (count - 1)) / count
    for i in range(count):
        a = x0 + 0.01 + i * (board + GAP)
        mesh.bevel_box(a, a + board, y0 + 0.016, y1 - 0.008, SHELF_UP + 0.006, SHELF_UP + SHELF_UP_T - 0.004, board_mat(i, salt), 0, 0.75 + salt + i * 0.13)
    for sx in (-1, 1):
        x = sx * (hx - POST - 0.08)
        mesh.box(x - 0.012, x + 0.012, y0 + 0.02, y1 - 0.01, SHELF_UP - 0.09, SHELF_UP + 0.004, IRON)
        mesh.box(x - 0.012, x + 0.012, y1 - 0.018, y1 + 0.004, SHELF_UP - 0.09, SHELF_UP - 0.062, IRON)


def vise(mesh, top):
    # Low-poly iron vise: the packs have no separate clamp mesh.
    cx, cy = 0.58, -0.28
    mesh.box(cx - 0.13, cx + 0.13, cy - 0.11, cy + 0.12, top, top + 0.032, IRON)
    mesh.box(cx - 0.10, cx + 0.10, cy - 0.095, cy - 0.028, top + 0.032, top + 0.145, IRON)
    mesh.box(cx - 0.092, cx + 0.092, cy + 0.034, cy + 0.100, top + 0.032, top + 0.145, IRON)
    mesh.box(cx - 0.084, cx + 0.084, cy - 0.028, cy - 0.012, top + 0.052, top + 0.128, FRAME, 1, 0.88)
    mesh.box(cx - 0.084, cx + 0.084, cy + 0.018, cy + 0.034, top + 0.052, top + 0.128, FRAME, 1, 0.90)
    mesh.box(cx - 0.018, cx + 0.018, cy - 0.19, cy + 0.12, top + 0.068, top + 0.100, IRON)
    mesh.box(cx - 0.014, cx + 0.014, cy - 0.23, cy - 0.19, top + 0.058, top + 0.110, IRON)
    mesh.box(cx - 0.070, cx + 0.070, cy - 0.248, cy - 0.228, top + 0.074, top + 0.094, IRON)
    mesh.box(cx - 0.012, cx + 0.012, cy - 0.248, cy - 0.228, top + 0.030, top + 0.138, IRON)


def corner_iron(mesh, x, y, sx, sy, z0, z1, cap_z0, cap_z1, arm=IRON_ARM, depth=IRON_ARM):
    xi = x - sx * arm
    yi = y - sy * depth
    x_in = x + sx * IRON_GAP
    y_in = y + sy * IRON_GAP
    xo = x_in + sx * IRON_T
    yo = y_in + sy * IRON_T
    mesh.box(min(xi, xo), max(xi, xo), min(y_in, yo), max(y_in, yo), z0, z1, IRON)
    mesh.box(min(x_in, xo), max(x_in, xo), min(yi, yo), max(yi, yo), z0, z1, IRON)
    mesh.box(min(xi, xo), max(xi, xo), min(yi, yo), max(yi, yo), cap_z0, cap_z1, IRON)
    rx = x - sx * 0.050
    ry = y - sy * min(0.050, depth * 0.45)
    rz = (z0 + z1) * 0.5
    mesh.box(rx - RIVET / 2, rx + RIVET / 2, min(yo, yo + sy * 0.006), max(yo, yo + sy * 0.006), rz - RIVET / 2, rz + RIVET / 2, IRON)
    mesh.box(min(xo, xo + sx * 0.006), max(xo, xo + sx * 0.006), ry - RIVET / 2, ry + RIVET / 2, rz - RIVET / 2, rz + RIVET / 2, IRON)


def build(spec):
    mesh = Mesh()
    hx, hy = WIDTH / 2, DEPTH / 2
    salt = spec["salt"]
    top_z0 = TOP - TOP_T
    apron_z1 = top_z0 + 0.004
    apron_z0 = apron_z1 - APRON
    back_z0 = TOP - 0.006
    back_z1 = HEIGHT
    panel_z0 = back_z0 + 0.028
    panel_z1 = back_z1 - 0.028

    legs = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            x_out = sx * (hx - INSET)
            y_out = sy * (hy - INSET)
            x_in = x_out - sx * LEG
            y_in = y_out - sy * LEG
            legs.append((min(x_out, x_in), max(x_out, x_in), min(y_out, y_in), max(y_out, y_in), sx, sy))
            mesh.bevel_box(min(x_out, x_in), max(x_out, x_in), min(y_out, y_in), max(y_out, y_in), 0.0, top_z0 + 0.006, FRAME, 2, 0.2 + sx + sy)

    # Stretchers and a plank shelf keep the bench in the same framed language as the crate.
    left = min(leg[0] for leg in legs)
    right = max(leg[1] for leg in legs)
    front = min(leg[2] for leg in legs)
    back = max(leg[3] for leg in legs)
    inner_x0 = left + LEG
    inner_x1 = right - LEG
    inner_y0 = front + LEG
    inner_y1 = back - LEG
    # Closed cabinet under the top, same framed boards as the crate.
    cab_z1 = apron_z0 - 0.008
    mesh.bevel_box(inner_x0, inner_x1, inner_y0, inner_y1, CAB_Z0, CAB_Z0 + 0.030, FRAME, 0, 0.11)
    mesh.bevel_box(inner_x0, inner_x1, back - 0.030, back, CAB_Z0, cab_z1, FRAME, 0, 0.13)
    mesh.bevel_box(left, left + 0.030, inner_y0, inner_y1, CAB_Z0, cab_z1, FRAME, 1, 0.15)
    mesh.bevel_box(right - 0.030, right, inner_y0, inner_y1, CAB_Z0, cab_z1, FRAME, 1, 0.17)
    mesh.bevel_box(inner_x0 + 0.008, inner_x1 - 0.008, inner_y0 + 0.01, back - 0.034, SHELF_Z, SHELF_Z + SHELF_T, board_mat(1, salt), 0, 0.42 + salt)
    door_y = front - 0.002
    mid = (inner_x0 + inner_x1) / 2
    cabinet_door(mesh, inner_x0 + 0.006, mid - 0.008, door_y, CAB_Z0 + 0.034, cab_z1 - 0.008, 0.51 + salt, True)
    cabinet_door(mesh, mid + 0.008, inner_x1 - 0.006, door_y, CAB_Z0 + 0.034, cab_z1 - 0.008, 0.57 + salt, False)

    mesh.bevel_box(inner_x0, inner_x1, front, front + 0.034, apron_z0, apron_z1, FRAME, 0, 0.21)
    mesh.bevel_box(inner_x0, inner_x1, back - 0.034, back, apron_z0, apron_z1, FRAME, 0, 0.23)
    mesh.bevel_box(left, left + 0.034, inner_y0, inner_y1, apron_z0, apron_z1, FRAME, 1, 0.25)
    mesh.bevel_box(right - 0.034, right, inner_y0, inner_y1, apron_z0, apron_z1, FRAME, 1, 0.27)

    # Proud rim, then lengthwise boards like the crate lid.
    mesh.bevel_box(-hx, hx, -hy, hy, top_z0, top_z0 + 0.012, FRAME, 0, 0.29 + salt)
    mesh.bevel_box(-hx, hx, -hy, -hy + RIM, top_z0, TOP, FRAME, 0, 0.31)
    mesh.bevel_box(-hx, hx, hy - RIM, hy, top_z0, TOP, FRAME, 0, 0.33)
    mesh.bevel_box(-hx, -hx + RIM, -hy, hy, top_z0, TOP, FRAME, 1, 0.35)
    mesh.bevel_box(hx - RIM, hx, -hy, hy, top_z0, TOP, FRAME, 1, 0.37)
    top_count = 5
    top_span = DEPTH - 2 * RIM
    top_board = (top_span - GAP * (top_count - 1)) / top_count
    for i in range(top_count):
        y0 = -hy + RIM + i * (top_board + GAP)
        mesh.bevel_box(-hx + RIM, hx - RIM, y0, y0 + top_board, TOP - 0.024, TOP - 0.006, board_mat(i, salt), 0, 0.58 + salt + i * 0.14)

    # Backboard: crate-style posts and recessed vertical boards.
    for sx in (-1, 1):
        x_out = sx * hx
        x_in = x_out - sx * POST
        mesh.bevel_box(min(x_out, x_in), max(x_out, x_in), hy - BACK_T, hy, back_z0, back_z1, FRAME, 2, 0.41 + sx)
    mesh.bevel_box(-hx, hx, hy - BACK_T, hy, back_z0, back_z0 + 0.028, FRAME, 0, 0.45)
    mesh.bevel_box(-hx, hx, hy - BACK_T, hy, back_z1 - 0.028, back_z1, FRAME, 0, 0.47)
    back_front = hy - BACK_T
    mesh.bevel_box(-hx + POST, hx - POST, back_front + PLANK - 0.004, hy - 0.006, panel_z0, panel_z1, FRAME, 0, 0.49)
    vertical_boards(mesh, -hx + POST, hx - POST, back_front + PLANK, panel_z0, panel_z1, 0.62 + salt, 8)
    top_shelf(mesh, hx, back_front, salt)
    vise(mesh, TOP)

    for sx in (-1, 1):
        for sy in (-1, 1):
            x = sx * (hx - INSET)
            y = sy * (hy - INSET)
            corner_iron(mesh, x, y, sx, sy, 0.018, 0.018 + IRON_H, 0.018 + IRON_GAP, 0.018 + IRON_GAP + IRON_T)
            corner_iron(mesh, sx * hx, sy * hy, sx, sy, TOP - IRON_H, TOP + IRON_GAP, TOP + IRON_GAP, TOP + IRON_GAP + IRON_T)
        corner_iron(mesh, sx * hx, hy, sx, 1, HEIGHT - IRON_H, HEIGHT + IRON_GAP, HEIGHT + IRON_GAP, HEIGHT + IRON_GAP + IRON_T, BACK_ARM, BACK_T + 0.012)
        corner_iron(mesh, sx * hx, hy, sx, 1, SHELF_UP - 0.02, SHELF_UP + 0.07, SHELF_UP + 0.07, SHELF_UP + 0.07 + IRON_T, BACK_ARM, BACK_T + 0.012)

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
    shutil.copy2(hoop_src, out / "WoodWorkbench.png")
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
        filepath=str(out / "WoodWorkbench.fbx"),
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
    print("exported", out / "WoodWorkbench.fbx")


clear()
bench = bake(build(BENCH))
render(bench)
export([bench])
