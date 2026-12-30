"""Build large dressed stone blocks with dark joints and weathered faces."""
from pathlib import Path

import bpy
from mathutils import Matrix, Vector


root = Path(__file__).resolve().parents[1]
house = root / "assets" / "extracted" / "FantasyStone" / "POLY-Fantasy_House__Builder"
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival"
preview = root / "Game" / "Logs" / "fantasy-stone"
texture_src = house / "T_Rock_Wall_A.png"
ATLAS = 1024
TILES = []
ROCK = []
ROCK_SIZE = 256


def bounds(obj):
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    lo = Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    hi = Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    return lo, hi


def apply(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def select_only(objects, active):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = active


def box(name, center, size):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.scale = size
    apply(obj)
    return obj


def bevel(obj, width=0.012):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = 1
    mod.limit_method = "ANGLE"
    bpy.ops.object.modifier_apply(modifier=mod.name)


def join(pieces, name):
    select_only(pieces, pieces[0])
    if len(pieces) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.name = name
    print(name, "faces", len(obj.data.polygons), "parts", len(pieces))
    return obj


def fit_bottom(obj):
    apply(obj)
    lo, hi = bounds(obj)
    obj.data.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)))
    obj.location = (0, 0, 0)
    print(obj.name, tuple(round(v, 3) for v in (bounds(obj)[1] - bounds(obj)[0])))
    return obj


def ensure_uv(obj):
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    return mesh.uv_layers.active.data


def unwrap_mortar(obj):
    uv = ensure_uv(obj)
    for loop in uv:
        loop.uv = (0.006, 0.006)


def unwrap_stone(obj, tile, flip=0):
    mesh = obj.data
    uv = ensure_uv(obj)
    u0, v0, u1, v1 = tile
    tile_w = u1 - u0
    tile_h = v1 - v0
    for poly in mesh.polygons:
        coords = [mesh.vertices[mesh.loops[i].vertex_index].co.copy() for i in poly.loop_indices]
        normal = poly.normal
        if abs(normal.z) >= abs(normal.x) and abs(normal.z) >= abs(normal.y):
            pts = [(c.x, c.y) for c in coords]
        elif abs(normal.x) >= abs(normal.y):
            pts = [(c.y, c.z) for c in coords]
        else:
            pts = [(c.x, c.z) for c in coords]
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        minx, maxx = min(xs), max(xs)
        miny, maxy = min(ys), max(ys)
        dx = max(maxx - minx, 1e-5)
        dy = max(maxy - miny, 1e-5)
        # Keep every corner inside this tile. Absolute UV insets larger than the
        # tile used to wrap onto the mortar band and leave flat grey faces.
        frac = 0.22 if min(dx, dy) < 0.18 else 0.08
        inset_u = tile_w * frac
        inset_v = tile_h * frac
        for loop_index, (px, py) in zip(poly.loop_indices, pts):
            su = (px - minx) / dx
            sv = (py - miny) / dy
            if flip & 1:
                su = 1 - su
            if flip & 2:
                sv = 1 - sv
            uv[loop_index].uv = (
                u0 + inset_u + su * (tile_w - 2 * inset_u),
                v0 + inset_v + sv * (tile_h - 2 * inset_v),
            )


def rock_luma(u, v):
    x = int(u * (ROCK_SIZE - 1)) % ROCK_SIZE
    y = int(v * (ROCK_SIZE - 1)) % ROCK_SIZE
    i = (y * ROCK_SIZE + x) * 4
    r, g, b = ROCK[i], ROCK[i + 1], ROCK[i + 2]
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def write_atlas(path):
    # Surface maps come from tools/build_surfaces.py so walls keep facet depth.
    if path.exists() and (path.parent / "StoneN.png").exists():
        TILES.clear()
        cols, rows = 8, 8
        tw, th, pad = 118, 110, 8
        for row in range(rows):
            for col in range(cols):
                x0 = pad + col * (tw + pad)
                y0 = pad + row * (th + pad)
                TILES.append((x0 / ATLAS, y0 / ATLAS, (x0 + tw) / ATLAS, (y0 + th) / ATLAS))
        return bpy.data.images.load(str(path))
    global ROCK
    rock = bpy.data.images.load(str(texture_src))
    rock.scale(ROCK_SIZE, ROCK_SIZE)
    ROCK = list(rock.pixels)
    image = bpy.data.images.new("StoneAtlas", ATLAS, ATLAS, alpha=False)
    pixels = [0.0] * (ATLAS * ATLAS * 4)

    def put(x, y, r, g, b):
        i = (y * ATLAS + x) * 4
        pixels[i] = r
        pixels[i + 1] = g
        pixels[i + 2] = b
        pixels[i + 3] = 1.0

    for y in range(ATLAS):
        for x in range(ATLAS):
            put(x, y, 0.155, 0.16, 0.165)

    TILES.clear()
    cols, rows = 8, 8
    tw, th, pad = 118, 110, 8
    for row in range(rows):
        for col in range(cols):
            index = row * cols + col
            x0 = pad + col * (tw + pad)
            y0 = pad + row * (th + pad)
            base = 0.34 + 0.012 * (index % 5)
            if index in (2, 9):
                base = 0.43
            cracks = ((
                ((0.12, 0.18), (0.38, 0.46), (0.58, 0.34), (0.84, 0.62)),
                ((0.22, 0.82), (0.40, 0.54), (0.66, 0.60), (0.86, 0.28)),
                ((0.10, 0.58), (0.34, 0.40), (0.52, 0.68), (0.78, 0.48)),
            )[index % 3],)
            for y in range(th):
                for x in range(tw):
                    n = rock_luma((x + index * 17) / tw, (y + index * 11) / th)
                    n2 = rock_luma((x * 1.7 + index * 9) / tw, (y * 1.4 + index * 5) / th)
                    shade = base + (n - 0.42) * 0.16 + (n2 - 0.42) * 0.06
                    edge = min(x, y, tw - 1 - x, th - 1 - y)
                    if edge < 12:
                        shade *= 0.72 + 0.023 * edge
                    if index % 4 == 1 and x < 22 and y > th - 26:
                        shade *= 0.82
                    if index % 5 == 3 and x > tw - 20 and y < 18:
                        shade *= 0.84
                    put(x0 + x, y0 + y, shade * 0.96, shade * 0.98, min(0.50, shade * 1.02))
            for crack in cracks:
                for step in range(len(crack) - 1):
                    ax, ay = crack[step]
                    bx, by = crack[step + 1]
                    for t in range(36):
                        px = int(x0 + (ax + (bx - ax) * t / 35) * (tw - 1))
                        py = int(y0 + (ay + (by - ay) * t / 35) * (th - 1))
                        for ox, oy in ((0, 0), (1, 0), (0, 1), (-1, 0), (0, -1)):
                            xx, yy = px + ox, py + oy
                            if x0 <= xx < x0 + tw and y0 <= yy < y0 + th:
                                put(xx, yy, 0.18, 0.185, 0.19)
            TILES.append((x0 / ATLAS, y0 / ATLAS, (x0 + tw) / ATLAS, (y0 + th) / ATLAS))

    image.pixels = pixels
    image.update()
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    preview_path = preview / "stone_atlas.png"
    image.filepath_raw = str(preview_path)
    image.save()
    return bpy.data.images.load(str(path))


def overlaps(a0, a1, b0, b1):
    return a0 < b1 and a1 > b0


def split_rect(x0, x1, z0, z1, hole):
    if not hole:
        return [(x0, x1, z0, z1)]
    hx0, hx1, hz0, hz1 = hole
    if not overlaps(x0, x1, hx0, hx1) or not overlaps(z0, z1, hz0, hz1):
        return [(x0, x1, z0, z1)]
    pieces = []
    if x0 < hx0:
        pieces.append((x0, min(x1, hx0), z0, z1))
    if x1 > hx1:
        pieces.append((max(x0, hx1), x1, z0, z1))
    mx0, mx1 = max(x0, hx0), min(x1, hx1)
    if mx1 - mx0 > 0.07:
        if z0 < hz0:
            pieces.append((mx0, mx1, z0, min(z1, hz0)))
        if z1 > hz1:
            pieces.append((mx0, mx1, max(z0, hz1), z1))
    return [piece for piece in pieces if piece[1] - piece[0] > 0.07 and piece[3] - piece[2] > 0.07]


def mortar_backing(width, height, thick, hole):
    if not hole:
        mortar = box("mortar", (0, 0, height / 2), (width - 0.02, thick * 0.78, height - 0.02))
        unwrap_mortar(mortar)
        return [mortar]
    hx0, hx1, hz0, hz1 = hole
    hole_w = hx1 - hx0
    jamb = (width - hole_w) / 2
    pieces = [
        box("left", (-(hole_w + jamb) / 2, 0, height / 2), (jamb, thick * 0.78, height)),
        box("right", ((hole_w + jamb) / 2, 0, height / 2), (jamb, thick * 0.78, height)),
        box("lintel", (0, 0, (hz1 + height) / 2), (hole_w, thick * 0.78, height - hz1)),
    ]
    if hz0 > 0.02:
        pieces.append(box("sill", (0, 0, hz0 / 2), (hole_w, thick * 0.78, hz0)))
    for piece in pieces:
        unwrap_mortar(piece)
    return pieces


def ashlar_wall(name, width, height, thick, hole=None):
    mortar = 0.030
    pieces = mortar_backing(width, height, thick, hole)
    rows = [0.38, 0.34, 0.40, 0.32, 0.36, 0.35, 0.33, 0.37]
    widths = [
        (0.62, 0.48, 0.70, 0.54, 0.58, 0.66, 0.42),
        (0.50, 0.68, 0.44, 0.60, 0.72, 0.46, 0.60),
        (0.74, 0.42, 0.56, 0.64, 0.50, 0.58, 0.56),
        (0.46, 0.60, 0.68, 0.40, 0.62, 0.54, 0.70),
        (0.58, 0.52, 0.46, 0.72, 0.44, 0.64, 0.64),
        (0.66, 0.40, 0.58, 0.50, 0.70, 0.48, 0.68),
        (0.44, 0.70, 0.52, 0.62, 0.48, 0.56, 0.68),
        (0.60, 0.54, 0.64, 0.42, 0.58, 0.66, 0.56),
    ]
    scale = (height - mortar * (len(rows) - 1)) / sum(rows)
    z = 0.0
    index = 0
    for row_i, raw_h in enumerate(rows):
        row_h = raw_h * scale
        usable = width - mortar * (len(widths[row_i]) - 1)
        sized = [usable * (w / sum(widths[row_i])) for w in widths[row_i]]
        if row_i % 2:
            sized[0] *= 0.62
            sized = [w * (usable / sum(sized)) for w in sized]
        x = -width / 2
        z0 = z
        z1 = height if row_i == len(rows) - 1 else z + row_h
        for block_w in sized:
            x0, x1 = x, x + block_w
            for sx0, sx1, sz0, sz1 in split_rect(x0, x1, z0, z1, hole):
                stone = box(
                    f"stone_{index}",
                    ((sx0 + sx1) / 2, 0, (sz0 + sz1) / 2),
                    (sx1 - sx0, thick, sz1 - sz0),
                )
                bevel(stone, 0.016)
                unwrap_stone(stone, TILES[index % len(TILES)], index)
                pieces.append(stone)
                index += 1
            x += block_w + mortar
        z += row_h + mortar
    wall = join(pieces, name)
    return fit_bottom(wall)


def make_floor():
    size, thick, mortar = 2.0, 0.18, 0.028
    backing = box("mortar", (0, 0, thick * 0.28), (size - 0.02, size - 0.02, thick * 0.56))
    unwrap_mortar(backing)
    pieces = [backing]
    # Mixed flagstones with turned neighbors, so long faces do not run parallel.
    stones = [
        (-1.000, -1.000, 0.50, 0.40),
        (-0.472, -1.000, 0.392, 0.40),
        (-1.000, -0.572, 0.36, 0.492),
        (-0.612, -0.572, 0.532, 0.492),
        (-0.052, -1.000, 0.40, 0.892),
        (0.376, -1.000, 0.624, 0.42),
        (0.376, -0.552, 0.624, 0.444),
        (-1.000, -0.052, 0.56, 0.46),
        (-1.000, 0.436, 0.56, 0.564),
        (-0.412, -0.052, 0.332, 1.052),
        (-0.052, -0.080, 0.48, 0.50),
        (0.456, -0.080, 0.544, 0.36),
        (0.456, 0.308, 0.544, 0.32),
        (-0.052, 0.448, 0.40, 0.552),
        (0.376, 0.656, 0.624, 0.344),
    ]
    for index, (x, y, width, depth) in enumerate(stones):
        paver = box(
            f"paver_{index}",
            (x + width / 2, y + depth / 2, thick * 0.64),
            (width, depth, thick * 0.70),
        )
        bevel(paver, 0.012)
        unwrap_stone(paver, TILES[index % len(TILES)], 0)
        pieces.append(paver)
    floor = join(pieces, "SM_Stone_Floor_Lvl_1")
    return fit_bottom(floor)


def make_pillar():
    width, height, mortar = 0.30, 2.80, 0.022
    backing = box("mortar", (0, 0, height / 2), (width * 0.78, width * 0.78, height - 0.01))
    unwrap_mortar(backing)
    pieces = [backing]
    rows = 8
    row_h = (height - mortar * (rows - 1)) / rows
    z = 0.0
    for i in range(rows):
        inset = 0.012 if i % 2 else 0.0
        block_h = row_h if i < rows - 1 else (height - z)
        stone = box(
            f"pillar_{i}",
            (0, 0, z + block_h / 2),
            (width - inset, width - inset, block_h),
        )
        bevel(stone, 0.012)
        unwrap_stone(stone, TILES[i % len(TILES)], i)
        pieces.append(stone)
        z += block_h + mortar
    pillar = join(pieces, "SM_Stone_Pillar_Lvl_1")
    return fit_bottom(pillar)


def paint(obj, image):
    mat = bpy.data.materials.new(obj.name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = image
    bsdf = nodes.new("ShaderNodeBsdfPrincipled")
    out_node = nodes.new("ShaderNodeOutputMaterial")
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def render(name, obj, front=False):
    lo, hi = bounds(obj)
    size = hi - lo
    scene = bpy.context.scene
    for other in bpy.data.objects:
        if other.type == "MESH":
            other.hide_render = other != obj
            other.hide_set(other != obj)
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 768
    scene.render.resolution_y = 768
    scene.render.filepath = str(preview / (name + ".png"))
    world = bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.18, 0.2, 0.22, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    center = (lo + hi) / 2
    span = max(size.x, size.y, size.z, 0.5)
    if front:
        cam.location = (center.x, center.y - span * 1.85, center.z)
        cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    elif name.endswith("_top"):
        cam.location = (center.x, center.y, center.z + span * 1.85)
        cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    else:
        cam.location = (center.x + span * 1.15, center.y - span * 1.45, center.z + span * 0.85)
        cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    light = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    light.data.energy = 3.2
    scene.collection.objects.link(light)
    light.rotation_euler = (0.7, 0.2, 0.4)
    bpy.ops.render.render(write_still=True)


if not texture_src.exists():
    raise SystemExit("Missing fantasy stone texture: " + str(texture_src))

out.mkdir(parents=True, exist_ok=True)
preview.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
image = write_atlas(out / "Stone.png")
floor_image = bpy.data.images.load(str(out / "StoneFloor.png")) if (out / "StoneFloor.png").exists() else image
meshes = [
    ashlar_wall("SM_Stone_Wall_Lvl_1", 4.0 / 3.0, 2.85, 0.22),
    ashlar_wall("SM_Stone_Door_Lvl_1", 4.0 / 3.0, 2.85, 0.22, hole=(-0.46, 0.46, 0.0, 2.20)),
    ashlar_wall("SM_Stone_Window_Lvl_1", 4.0 / 3.0, 2.85, 0.22, hole=(-0.35, 0.35, 1.04, 2.20)),
    make_floor(),
    make_pillar(),
]
for mesh in meshes:
    paint(mesh, floor_image if mesh.name.startswith("SM_Stone_Floor") else image)
render("stone_wall_export", meshes[0])
render("stone_wall_front", meshes[0], front=True)
render("stone_door_export", meshes[1])
render("stone_window_export", meshes[2])
render("stone_floor_export", meshes[3])
render("stone_floor_top", meshes[3])
render("stone_pillar_export", meshes[4])

for obj in meshes:
    obj.hide_set(False)
    obj.hide_render = False
    obj.hide_viewport = False
select_only(meshes, meshes[0])
bpy.ops.export_scene.fbx(
    filepath=str(out / "Stone.fbx"),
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
fbm = out / "Stone.fbm"
if fbm.exists():
    for leftover in fbm.iterdir():
        leftover.unlink()
    fbm.rmdir()
print("exported Stone", out / "Stone.fbx", (out / "Stone.fbx").stat().st_size)
