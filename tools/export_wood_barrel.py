"""Build a closed wooden storage barrel matching the metal drum.

The survival packs only include metal barrels. Wood faces use the same
Animpic wood maps as the cabin walls; iron hoops stay on the Construction
palette. Native size matches SM_Barrel so the existing 1.7 storage scale
keeps both drums at chest height.
"""
from pathlib import Path
import math
import shutil

import bpy
from mathutils import Matrix, Vector


root = Path(__file__).resolve().parents[1]
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival"
preview = root / "Game" / "Logs" / "barrels"
wood_src = out / "Wood.png"
hoop_src = out / "Construction.png"
if not hoop_src.exists():
    hoop_src = root / "assets" / "extracted" / "Collection3" / "POLY_SurvivalConstructionKit_Unity" / "MainTexture.png"

SIDES = 12
HEIGHT = 0.792
# The drum is drawn at 1.7 so the staves reach chest height. Grain stays
# the same world size as cabin floors and walls.
SCALE = 1.7
GRAIN = 0.82 * SCALE
STAVE_V = 0.11 * SCALE
GROOVE = 0.007
RING = SIDES * 2
# Recess the lid a little under the stave tops so the chime reads as a rim.
LID_DROP = 0.016
LID_RADIUS = 0.190
WOOD, HOOP, CORK = 0, 1, 2
# Same native drum as SM_Barrel: about 0.47 m across and 0.79 m tall.
PROFILE = (
    (0.000, 0.208, "wood"),
    (0.046, 0.220, "wood"),
    (0.062, 0.232, "hoop"),
    (0.098, 0.232, "hoop"),
    (0.116, 0.224, "wood"),
    (0.250, 0.237, "wood"),
    (0.368, 0.237, "wood"),
    (0.382, 0.248, "hoop"),
    (0.418, 0.248, "hoop"),
    (0.432, 0.237, "wood"),
    (0.542, 0.237, "wood"),
    (0.676, 0.224, "wood"),
    (0.694, 0.232, "hoop"),
    (0.730, 0.232, "hoop"),
    (0.746, 0.220, "wood"),
    (0.792, 0.208, "wood"),
)
HOOP_UV = (0.749, 0.608)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def add_face(verts, faces, uvs, mats, points, face_uvs, material):
    start = len(verts)
    verts.extend(points)
    faces.append(tuple(range(start, start + len(points))))
    uvs.append(face_uvs)
    mats.append(material)


def stave_uv(index, z, corner):
    # Grain runs up each stave, with a per-stave offset so neighbours differ.
    return (z * GRAIN, (index + corner) * STAVE_V)


def lid_uv(point):
    return (point[0] * GRAIN, point[1] * GRAIN)


def wall_uv(point):
    # Inner lid walls stand upright, so the across axis follows the rim.
    return (point[2] * GRAIN, math.atan2(point[1], point[0]) * LID_RADIUS * GRAIN)


def ring_point(index, radius, z, wood):
    stave = index // 2
    if index % 2 == 0:
        angle = 2 * math.pi * stave / SIDES
        r = radius - (GROOVE if wood else 0.0)
    else:
        angle = 2 * math.pi * stave / SIDES + math.pi / SIDES
        r = radius
    return (r * math.cos(angle), r * math.sin(angle), z)


def hoop_uvs(count):
    u, v = HOOP_UV
    offsets = ((-0.004, -0.004), (0.004, -0.004), (0.004, 0.004), (-0.004, 0.004))
    return tuple((u + offsets[i % 4][0], v + offsets[i % 4][1]) for i in range(count))


def stave_corners(index):
    stave = index // 2
    if index % 2 == 0:
        return stave, 0.0, 0.5
    return stave, 0.5, 1.0


def build():
    verts, faces, uvs, mats = [], [], [], []
    rings = []
    for z, radius, kind in PROFILE:
        ring = []
        wood = kind == "wood"
        for i in range(RING):
            ring.append(len(verts))
            verts.append(ring_point(i, radius, z, wood))
        rings.append((ring, kind, z))

    for r in range(len(rings) - 1):
        lower, lower_kind, z0 = rings[r]
        upper, upper_kind, z1 = rings[r + 1]
        hoop = lower_kind == "hoop" or upper_kind == "hoop"
        for i in range(RING):
            j = (i + 1) % RING
            points = (verts[lower[i]], verts[lower[j]], verts[upper[j]], verts[upper[i]])
            if hoop:
                add_face(verts, faces, uvs, mats, points, hoop_uvs(4), HOOP)
            else:
                stave, c0, c1 = stave_corners(i)
                add_face(
                    verts,
                    faces,
                    uvs,
                    mats,
                    points,
                    (stave_uv(stave, z0, c0), stave_uv(stave, z0, c1), stave_uv(stave, z1, c1), stave_uv(stave, z1, c0)),
                    WOOD,
                )

    def cap(ring, z, up):
        center = (0.0, 0.0, z)
        order = list(ring) if up else list(reversed(ring))
        for i in range(RING):
            a = verts[order[i]]
            b = verts[order[(i + 1) % RING]]
            add_face(verts, faces, uvs, mats, (center, a, b), (lid_uv(center), lid_uv(a), lid_uv(b)), WOOD)

    cap(rings[0][0], 0.0, False)

    lid_z = HEIGHT - LID_DROP
    inner_top, lid_ring = [], []
    for i in range(RING):
        inner_top.append(len(verts))
        verts.append(ring_point(i, LID_RADIUS, HEIGHT, False))
        lid_ring.append(len(verts))
        verts.append(ring_point(i, LID_RADIUS, lid_z, False))
    top_ring = rings[-1][0]
    for i in range(RING):
        j = (i + 1) % RING
        stave, c0, c1 = stave_corners(i)
        # Flat stave ends around the opening, then the inner wall down to the lid.
        add_face(
            verts,
            faces,
            uvs,
            mats,
            (verts[top_ring[i]], verts[top_ring[j]], verts[inner_top[j]], verts[inner_top[i]]),
            (
                stave_uv(stave, HEIGHT, c0),
                stave_uv(stave, HEIGHT, c1),
                lid_uv(verts[inner_top[j]]),
                lid_uv(verts[inner_top[i]]),
            ),
            WOOD,
        )
        add_face(
            verts,
            faces,
            uvs,
            mats,
            (verts[inner_top[i]], verts[lid_ring[i]], verts[lid_ring[j]], verts[inner_top[j]]),
            (
                wall_uv(verts[inner_top[i]]),
                wall_uv(verts[lid_ring[i]]),
                wall_uv(verts[lid_ring[j]]),
                wall_uv(verts[inner_top[j]]),
            ),
            WOOD,
        )
    cap(lid_ring, lid_z, True)
    lid_boards(verts, faces, uvs, mats, lid_z)

    bung_z = lid_z + 0.010
    bung_r, bung_z0, bung_z1 = 0.026, bung_z - 0.002, min(HEIGHT - 0.002, bung_z + 0.006)
    bung_b, bung_t = [], []
    bung_sides = 8
    for i in range(bung_sides):
        angle = 2 * math.pi * i / bung_sides
        bung_b.append((0.068 + bung_r * math.cos(angle), bung_r * math.sin(angle), bung_z0))
        bung_t.append((0.068 + bung_r * math.cos(angle), bung_r * math.sin(angle), bung_z1))
    for i in range(bung_sides):
        j = (i + 1) % bung_sides
        add_face(
            verts,
            faces,
            uvs,
            mats,
            (bung_b[i], bung_b[j], bung_t[j], bung_t[i]),
            (stave_uv(i, bung_z0, 0), stave_uv(i, bung_z0, 1), stave_uv(i, bung_z1, 1), stave_uv(i, bung_z1, 0)),
            CORK,
        )
    bung_center = (0.068, 0.0, bung_z1)
    for i in range(bung_sides):
        add_face(
            verts,
            faces,
            uvs,
            mats,
            (bung_center, bung_t[i], bung_t[(i + 1) % bung_sides]),
            (lid_uv(bung_center), lid_uv(bung_t[i]), lid_uv(bung_t[(i + 1) % bung_sides])),
            CORK,
        )

    mesh = bpy.data.meshes.new("SM_Wood_Barrel")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    mesh.uv_layers.new(name="UVMap")
    layer = mesh.uv_layers.active.data
    for poly, face_uvs, material in zip(mesh.polygons, uvs, mats):
        poly.material_index = material
        poly.use_smooth = False
        for loop, uv in zip(poly.loop_indices, face_uvs):
            layer[loop].uv = uv
    wood = bpy.data.materials.new("Wood")
    hoop = bpy.data.materials.new("Hoop")
    cork = bpy.data.materials.new("Cork")
    mesh.materials.append(wood)
    mesh.materials.append(hoop)
    mesh.materials.append(cork)
    obj = bpy.data.objects.new("SM_Wood_Barrel", mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def lid_boards(verts, faces, uvs, mats, lid_z):
    # A barrel head is a few boards, not a blank disk. Gaps and proud edges
    # give the lid the same plank depth as the cabin floor.
    count, gap, thick, inset = 4, 0.008, 0.010, 0.012
    radius = LID_RADIUS - inset
    span = radius * 2
    board = (span - gap * (count - 1)) / count
    z0, z1 = lid_z + 0.001, lid_z + thick

    def chord(y):
        yy = min(abs(y), radius - 0.001)
        return math.sqrt(max(0.0, radius * radius - yy * yy))

    def board_uvs(points):
        ranges = [max(p[axis] for p in points) - min(p[axis] for p in points) for axis in range(3)]
        along = 0 if ranges[0] > 1e-5 else max(range(3), key=lambda axis: ranges[axis])
        others = [axis for axis in range(3) if axis != along]
        across = others[0] if ranges[others[0]] >= ranges[others[1]] else others[1]
        return tuple((point[along] * GRAIN, point[across] * GRAIN) for point in points)

    def add_box(x0, x1, y0, y1):
        p = {
            "lbf": (x0, y0, z0), "rbf": (x1, y0, z0), "rbb": (x1, y1, z0), "lbb": (x0, y1, z0),
            "ltf": (x0, y0, z1), "rtf": (x1, y0, z1), "rtb": (x1, y1, z1), "ltb": (x0, y1, z1),
        }
        faces_pts = (
            (p["ltf"], p["rtf"], p["rtb"], p["ltb"]),
            (p["lbf"], p["rbf"], p["rtf"], p["ltf"]),
            (p["rbb"], p["lbb"], p["ltb"], p["rtb"]),
            (p["lbb"], p["lbf"], p["ltf"], p["ltb"]),
            (p["rbf"], p["rbb"], p["rtb"], p["rtf"]),
        )
        for points in faces_pts:
            add_face(verts, faces, uvs, mats, points, board_uvs(points), WOOD)

    for i in range(count):
        y0 = -radius + i * (board + gap)
        y1 = y0 + board
        half = min(chord(y0), chord(y1))
        add_box(-half, half, y0, y1)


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
    obj.name = "SM_Wood_Barrel"
    obj.data.name = "SM_Wood_Barrel"
    print(
        "SM_Wood_Barrel",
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
    # Replacing slots must not drop hoop or cork indices back onto wood.
    indices = [poly.material_index for poly in obj.data.polygons]
    obj.data.materials.clear()
    for material in materials:
        obj.data.materials.append(material)
    for poly, material in zip(obj.data.polygons, indices):
        poly.material_index = material


def paint_preview(obj):
    wood = bpy.data.materials.new("WoodPreview")
    nodes = wood.node_tree.nodes
    links = wood.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    image = image_node(nodes, wood_src)
    tint = nodes.new("ShaderNodeMix")
    tint.data_type = "RGBA"
    tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1
    tint.inputs["B"].default_value = (0.66, 0.46, 0.29, 1)
    links.new(image.outputs["Color"], tint.inputs["A"])
    links.new(tint.outputs["Result"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])

    hoop = bpy.data.materials.new("HoopPreview")
    nodes = hoop.node_tree.nodes
    links = hoop.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    shader.inputs["Base Color"].default_value = (0.39, 0.41, 0.45, 1)
    shader.inputs["Metallic"].default_value = 0.65
    shader.inputs["Roughness"].default_value = 0.45
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])

    cork = bpy.data.materials.new("CorkPreview")
    nodes = cork.node_tree.nodes
    links = cork.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    image = image_node(nodes, wood_src)
    tint = nodes.new("ShaderNodeMix")
    tint.data_type = "RGBA"
    tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1
    tint.inputs["B"].default_value = (0.78, 0.64, 0.40, 1)
    links.new(image.outputs["Color"], tint.inputs["A"])
    links.new(tint.outputs["Result"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])

    set_materials(obj, (wood, hoop, cork))


def render(obj):
    preview.mkdir(parents=True, exist_ok=True)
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
    scene.render.resolution_x = 480
    scene.render.resolution_y = 480
    scene.render.film_transparent = True
    scene.render.filepath = str(preview / "SM_Wood_Barrel.png")
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    bpy.ops.render.render(write_still=True)


def export(obj):
    out.mkdir(parents=True, exist_ok=True)
    shutil.copy2(hoop_src, out / "WoodBarrel.png")
    # Restore the export materials after the preview paint.
    wood = bpy.data.materials.get("Wood") or bpy.data.materials.new("Wood")
    hoop = bpy.data.materials.get("Hoop") or bpy.data.materials.new("Hoop")
    cork = bpy.data.materials.get("Cork") or bpy.data.materials.new("Cork")
    set_materials(obj, (wood, hoop, cork))
    counts = {}
    for poly in obj.data.polygons:
        counts[poly.material_index] = counts.get(poly.material_index, 0) + 1
    if counts.get(HOOP, 0) == 0:
        raise SystemExit("Wood barrel export lost the metal hoop faces")
    if counts.get(CORK, 0) == 0:
        raise SystemExit("Wood barrel export lost the cork bung faces")
    print("material faces", counts)
    uv = obj.data.uv_layers.active.data
    collapsed = 0
    for poly in obj.data.polygons:
        if poly.material_index != WOOD:
            continue
        coords = [uv[i].uv for i in poly.loop_indices]
        us = [c.x for c in coords]
        vs = [c.y for c in coords]
        if max(us) - min(us) < 1e-4 or max(vs) - min(vs) < 1e-4:
            collapsed += 1
    if collapsed:
        raise SystemExit(f"Wood barrel has {collapsed} wood faces without board UVs")
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=str(out / "WoodBarrel.fbx"),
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
    print("exported", out / "WoodBarrel.fbx")


clear()
barrel = bake(build())
render(barrel)
export(barrel)
