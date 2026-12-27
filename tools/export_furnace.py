"""Build a stone blast furnace from the same dressed blocks as the stone walls.

The silhouette follows a round kiln: stone plinth, domed body, front mouth and
chimney. Faces use the wall atlas. There are no carved plaques or extra trim.
The chimney stays open and sooty inside. The firebox is fully blackened.
Stones keep the same dressed size and grey as the walls.
"""
from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Matrix, Vector


root = Path(__file__).resolve().parents[1]
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival"
preview = root / "Game" / "Logs" / "furnace"
stone_src = out / "Stone.png"
furnace_tex = out / "Furnace.png"
ATLAS = 1024
TILES = []
JOINT = 0.028
# Top padding of the 1024 atlas. Stone tiles stay untouched so the wall bump matches.
SOOT = (0.04, 0.983, 0.96, 0.991)
MORTAR = (0.04, 0.993, 0.96, 0.999)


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


def box(name, center, size, yaw=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.scale = size
    obj.rotation_euler = (0.0, 0.0, yaw)
    apply(obj)
    return obj


def cylinder(name, center, radius, height, verts=20):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=height, location=center)
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    apply(obj)
    return obj


def sphere(name, center, radius, scale=(1.0, 1.0, 1.0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=radius, location=center)
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.scale = scale
    apply(obj)
    return obj


def bevel(obj, width=0.014):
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


def unwrap_fill(obj, uv_point):
    uv = ensure_uv(obj)
    for loop in uv:
        loop.uv = uv_point


def unwrap_mortar(obj):
    unwrap_patch(obj, MORTAR)


def face_axes(poly, mesh):
    coords = [mesh.vertices[mesh.loops[i].vertex_index].co.copy() for i in poly.loop_indices]
    normal = poly.normal
    if abs(normal.z) >= abs(normal.x) and abs(normal.z) >= abs(normal.y):
        pts = [(c.x, c.y) for c in coords]
    elif abs(normal.x) >= abs(normal.y):
        pts = [(c.y, c.z) for c in coords]
    else:
        pts = [(c.x, c.z) for c in coords]
    return pts


def unwrap_stone(obj, tile, flip=0):
    mesh = obj.data
    uv = ensure_uv(obj)
    u0, v0, u1, v1 = tile
    tile_w = u1 - u0
    tile_h = v1 - v0
    for poly in mesh.polygons:
        pts = face_axes(poly, mesh)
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


def unwrap_patch(obj, patch, salt=0):
    mesh = obj.data
    uv = ensure_uv(obj)
    u0, v0, u1, v1 = patch
    span_u = u1 - u0
    span_v = v1 - v0
    for poly in mesh.polygons:
        pts = face_axes(poly, mesh)
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        minx, maxx = min(xs), max(xs)
        miny, maxy = min(ys), max(ys)
        dx = max(maxx - minx, 1e-5)
        dy = max(maxy - miny, 1e-5)
        for loop_index, (px, py) in zip(poly.loop_indices, pts):
            su = (px - minx) / dx
            sv = (py - miny) / dy
            # Corner UVs sit on 0 and 1. A modulo wrap would collapse both
            # corners onto the same texel and leave a flat untextured face.
            uv[loop_index].uv = (
                u0 + 0.04 * span_u + su * span_u * 0.92,
                v0 + 0.18 * span_v + sv * span_v * 0.64,
            )


def unwrap_soot(obj, salt=0):
    unwrap_patch(obj, SOOT, salt)


def mix(n):
    n = (n ^ (n >> 16)) * 0x7FEB352D & 0xFFFFFFFF
    n = (n ^ (n >> 15)) * 0x846CA68B & 0xFFFFFFFF
    return n ^ (n >> 16)


def load_tiles():
    TILES.clear()
    cols, rows = 8, 8
    tw, th, pad = 118, 110, 8
    for row in range(rows):
        for col in range(cols):
            x0 = pad + col * (tw + pad)
            y0 = pad + row * (th + pad)
            TILES.append((x0 / ATLAS, y0 / ATLAS, (x0 + tw) / ATLAS, (y0 + th) / ATLAS))
    return bpy.data.images.load(str(stone_src))


def write_furnace_atlas(stone):
    width, height = stone.size
    pixels = list(stone.pixels)
    def paint_band(y0, y1, base, span):
        for y in range(y0, y1):
            for x in range(width):
                n = mix(x * 374761 + y * 668265)
                grit = (n % 1000) / 1000
                soot = base + span * grit
                cool = 0.004 * ((n >> 8) % 5) / 4
                i = (y * width + x) * 4
                pixels[i] = soot
                pixels[i + 1] = soot * 0.98 + cool
                pixels[i + 2] = soot * 1.02 + cool
                pixels[i + 3] = 1.0

    # Leave the dressed-stone tiles exactly as on the walls. Bands sit in the top pad.
    paint_band(1006, 1015, 0.010, 0.010)
    paint_band(1016, 1023, 0.20, 0.045)
    image = bpy.data.images.new("FurnaceAtlas", width, height, alpha=False)
    image.pixels = pixels
    image.filepath_raw = str(furnace_tex)
    image.file_format = "PNG"
    image.save()
    return image


def stone_block(name, center, size, yaw, index, pieces, outer_scale=1.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0.0, 0.0, 0.0))
    block = bpy.context.view_layer.objects.active
    block.name = name
    block.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if abs(outer_scale - 1.0) > 1e-4:
        half_t = size[1] * 0.5
        for vert in block.data.vertices:
            # Ring yaw puts local -Y toward the outside, so the outer face can widen.
            outward = max(0.0, min(1.0, (half_t - vert.co.y) / max(size[1], 1e-5)))
            vert.co.x *= 1.0 + (outer_scale - 1.0) * outward
    block.location = center
    block.rotation_euler = (0.0, 0.0, yaw)
    apply(block)
    bevel(block, 0.010)
    unwrap_stone(block, TILES[index % len(TILES)], index)
    pieces.append(block)
    return index + 1


def ring(pieces, index, radius, z, height, thick, count, salt, skip=None):
    # Wedge blocks fill the ring: inner faces keep a mortar joint, outer faces meet.
    # Rectangular chords either left open gaps or overlapped and flickered.
    inner = max(0.12, radius - thick * 0.5)
    outer = radius + thick * 0.5
    chord = max(0.16, 2 * inner * sin(pi / count) - 0.012)
    outer_chord = max(chord, 2 * outer * sin(pi / count) - 0.012)
    outer_scale = outer_chord / chord
    for i in range(count):
        angle = (i + 0.5 * (salt % 2)) * (2 * pi / count)
        if skip and skip(angle, z, height):
            continue
        x = radius * cos(angle)
        y = radius * sin(angle)
        index = stone_block(
            f"ring_{index}",
            (x, y, z + height / 2),
            (chord, thick, height),
            angle + pi / 2,
            index,
            pieces,
            outer_scale,
        )
    return index


def in_mouth(angle, z, height):
    # Front faces Blender -Y, matching the later Unity forward axis after export.
    facing = abs(((angle + pi / 2 + pi) % (2 * pi)) - pi)
    mid = z + height / 2
    return facing < 0.58 and 0.32 < mid < 1.16


def soot_box(name, center, size, pieces, salt):
    liner = box(name, center, size)
    unwrap_soot(liner, salt)
    pieces.append(liner)
    return liner


def cut_box(obj, center, size):
    cutter = box("cutter", center, size)
    mod = obj.modifiers.new("Cut", "BOOLEAN")
    mod.operation = "DIFFERENCE"
    mod.solver = "EXACT"
    mod.object = cutter
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(cutter, do_unlink=True)
    mesh = obj.data
    if mesh.uv_layers:
        mesh.uv_layers.remove(mesh.uv_layers[0])


def make_furnace():
    pieces = []
    index = 0

    plinth = cylinder("plinth_mortar", (0, 0, 0.15), 0.84, 0.28, 18)
    unwrap_mortar(plinth)
    pieces.append(plinth)
    index = ring(pieces, index, 1.00, 0.0, 0.175, 0.26, 16, 0)
    index = ring(pieces, index, 1.00, 0.191, 0.151, 0.26, 16, 1)

    dome = sphere("body_mortar", (0, 0, 0.92), 0.77, (1.0, 1.0, 0.92))
    # Open the firebox through the mortar core so the mouth never shows grey fill.
    cut_box(dome, (0.0, -0.50, 0.720), (0.64, 0.88, 0.54))
    unwrap_mortar(dome)
    pieces.append(dome)

    courses = (
        (0.358, 0.236, 0.92, 0.24, 15, 1),
        (0.610, 0.216, 0.88, 0.23, 14, 0),
        (0.842, 0.216, 0.80, 0.22, 13, 1),
        (1.074, 0.200, 0.70, 0.22, 12, 0),
        (1.290, 0.180, 0.58, 0.21, 11, 1),
        (1.486, 0.160, 0.46, 0.20, 10, 0),
        (1.662, 0.112, 0.34, 0.18, 8, 1),
    )
    for z, height, radius, thick, count, salt in courses:
        index = ring(pieces, index, radius, z, height, thick, count, salt, in_mouth)

    for side in (-1, 1):
        index = stone_block(
            f"jamb_{side}",
            (side * 0.42, -0.88, 0.625),
            (0.20, 0.24, 0.55),
            0.0,
            index,
            pieces,
        )
        index = stone_block(
            f"jamb_b_{side}",
            (side * 0.42, -0.88, 0.968),
            (0.20, 0.24, 0.12),
            0.0,
            index,
            pieces,
        )
    index = stone_block("sill", (0, -0.90, 0.415), (0.68, 0.26, 0.13), 0.0, index, pieces)
    index = stone_block("lintel", (0, -0.88, 1.168), (0.80, 0.22, 0.14), 0.0, index, pieces)

    # Hollow soot lining with shared edges kept apart so inner corners do not flicker.
    soot_box("hearth_floor", (0.0, -0.48, 0.514), (0.54, 0.50, 0.028), pieces, 6)
    soot_box("hearth_ceil", (0.0, -0.48, 0.966), (0.54, 0.50, 0.028), pieces, 7)
    soot_box("hearth_back", (0.0, -0.244, 0.745), (0.50, 0.028, 0.404), pieces, 8)
    soot_box("hearth_l", (-0.256, -0.48, 0.745), (0.028, 0.46, 0.404), pieces, 9)
    soot_box("hearth_r", (0.256, -0.48, 0.745), (0.028, 0.46, 0.404), pieces, 10)

    # Open flue: outer dressed stones, inner soot liner, no mortar plug or lid.
    z = 1.78
    width = 0.50
    thick = 0.11
    inner = width / 2 - thick
    for course in range(4):
        height = 0.18
        shift = 0.025 if course % 2 else 0.0
        faces = (
            ((shift, width / 2 - thick / 2, z + height / 2), (width - 0.008, thick, height)),
            ((-shift, -(width / 2 - thick / 2), z + height / 2), (width - 0.008, thick, height)),
            ((width / 2 - thick / 2, shift, z + height / 2), (thick, width - thick * 2 - 0.016, height)),
            ((-(width / 2 - thick / 2), -shift, z + height / 2), (thick, width - thick * 2 - 0.016, height)),
        )
        for center, size in faces:
            index = stone_block(
                f"chimney_{index}",
                center,
                size,
                0.0,
                index,
                pieces,
            )
        z += height + JOINT
    flue_top = z
    liner_h = flue_top - 1.82
    liner_z = 1.82 + liner_h / 2
    liner_t = 0.016
    liner_in = inner - 0.032
    soot_box("flue_n", (0, liner_in - liner_t / 2, liner_z), (liner_in * 2 - 0.01, liner_t, liner_h), pieces, 1)
    soot_box("flue_s", (0, -(liner_in - liner_t / 2), liner_z), (liner_in * 2 - 0.01, liner_t, liner_h), pieces, 2)
    soot_box("flue_e", (liner_in - liner_t / 2, 0, liner_z), (liner_t, liner_in * 2 - liner_t * 2 - 0.012, liner_h), pieces, 3)
    soot_box("flue_w", (-(liner_in - liner_t / 2), 0, liner_z), (liner_t, liner_in * 2 - liner_t * 2 - 0.012, liner_h), pieces, 4)
    soot_box("flue_floor", (0, 0, 1.81), (liner_in * 2 - 0.01, liner_in * 2 - 0.01, 0.02), pieces, 5)

    rim = 0.54
    rim_t = 0.12
    rim_z = flue_top + 0.062
    for name, center, size in (
        ("rim_n", (0, rim / 2 - rim_t / 2, rim_z), (rim - 0.008, rim_t, 0.10)),
        ("rim_s", (0, -(rim / 2 - rim_t / 2), rim_z), (rim - 0.008, rim_t, 0.10)),
        ("rim_e", (rim / 2 - rim_t / 2, 0, rim_z), (rim_t, rim - rim_t * 2 - 0.016, 0.10)),
        ("rim_w", (-(rim / 2 - rim_t / 2), 0, rim_z), (rim_t, rim - rim_t * 2 - 0.016, 0.10)),
    ):
        index = stone_block(name, center, size, 0.0, index, pieces)

    furnace = join(pieces, "SM_Furnace")
    return fit_bottom(furnace)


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


def render(name, obj, view="iso"):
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
    scene.render.film_transparent = True
    world = bpy.data.worlds.new("w")
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.18, 0.2, 0.22, 1)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    center = (lo + hi) / 2
    span = max(size.x, size.y, size.z, 0.5)
    if view == "front":
        cam.location = (center.x, center.y - span * 1.85, center.z)
        cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    elif view == "mouth":
        cam.location = (0.18, center.y - span * 0.95, 0.78)
        target = Vector((0.0, -0.45, 0.74))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    elif view == "top":
        cam.location = (center.x + 0.15, center.y - 0.35, hi.z + span * 0.95)
        target = Vector((center.x, center.y, hi.z - 0.35))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
    else:
        cam.location = (center.x + span * 1.15, center.y - span * 1.45, center.z + span * 0.85)
        cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    light = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    light.data.energy = 3.2
    scene.collection.objects.link(light)
    light.rotation_euler = (0.7, 0.2, 0.4)
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam, do_unlink=True)
    bpy.data.objects.remove(light, do_unlink=True)


if not stone_src.exists():
    raise SystemExit("Missing stone atlas: " + str(stone_src))

out.mkdir(parents=True, exist_ok=True)
preview.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
stone = load_tiles()
image = write_furnace_atlas(stone)
furnace = make_furnace()
paint(furnace, image)
render("furnace_export", furnace)
render("furnace_front", furnace, "front")
render("furnace_mouth", furnace, "mouth")
render("furnace_top", furnace, "top")
furnace.hide_set(False)
furnace.hide_render = False
select_only([furnace], furnace)
bpy.ops.export_scene.fbx(
    filepath=str(out / "Furnace.fbx"),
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
print("exported Furnace", out / "Furnace.fbx", (out / "Furnace.fbx").stat().st_size)
