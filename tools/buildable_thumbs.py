"""Render missing construction-kit thumbnails. Run with Blender, not CPython.

blender --background --python tools/buildable_thumbs.py -- <mesh> [<mesh> ...]
"""
from pathlib import Path
import sys

import bpy
from mathutils import Vector


root = Path(__file__).resolve().parents[1]
src = root / "assets" / "extracted" / "Collection3" / "POLY_SurvivalConstructionKit_Unity"
kit = root / "assets" / "extracted" / "Collection3" / "POLY_SurvivalKit_Unity"
wood = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "WoodBarrel.fbx"
crate = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "WoodCrate.fbx"
workbench = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "WoodWorkbench.fbx"
furnace = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "Furnace.fbx"
stone_texture = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "Stone.png"
furnace_texture = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "Furnace.png"
texture = src / "MainTexture.png"
kit_texture = kit / "Polygon_Texture.png"
wood_texture = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival" / "Wood.png"
out = root / "Game" / "Builds" / "Buildable" / "thumbs"
meshes = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []


def world_bounds(obj):
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    lo = Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    hi = Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    return lo, hi


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mesh_source(name):
    construction = src / f"{name}.fbx"
    if construction.exists():
        return construction, texture
    packed = kit / f"{name}.fbx"
    if packed.exists():
        return packed, kit_texture
    if name == "SM_Wood_Barrel" and wood.exists():
        return wood, wood_texture
    if name == "SM_Wood_Crate" and crate.exists():
        return crate, wood_texture
    if name == "SM_Wood_Workbench" and workbench.exists():
        return workbench, wood_texture
    if name == "SM_Furnace" and furnace.exists():
        return furnace, furnace_texture
    return None, None


def import_mesh(name):
    fbx, _ = mesh_source(name)
    if fbx is None:
        print("missing", name)
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    imported = [obj for obj in bpy.data.objects if obj not in before and obj.type == "MESH"]
    if not imported:
        print("no-mesh", name)
        return None
    bpy.ops.object.select_all(action="DESELECT")
    for obj in imported:
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    chosen = next((part for part in imported if part.name == name or part.data.name == name), imported[0])
    for part in imported:
        if part != chosen:
            bpy.data.objects.remove(part, do_unlink=True)
    bpy.context.view_layer.objects.active = chosen
    obj = chosen
    lo, hi = world_bounds(obj)
    obj.location -= Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    bpy.context.view_layer.update()
    return obj


def wood_material(name, tint):
    mat = bpy.data.materials.new(name)
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    image = nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(str(wood_texture), check_existing=True)
    mix = nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 1
    mix.inputs["B"].default_value = tint
    links.new(image.outputs["Color"], mix.inputs["A"])
    links.new(mix.outputs["Result"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    return mat


def metal_material(name):
    hoop = bpy.data.materials.new(name)
    nodes = hoop.node_tree.nodes
    links = hoop.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    shader.inputs["Base Color"].default_value = (0.42, 0.44, 0.47, 1)
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    return hoop


def paint(obj, path):
    if obj.name in ("SM_Wood_Crate", "SM_Wood_Workbench"):
        woods = (
            wood_material("CrateFrame", (0.60, 0.39, 0.24, 1)),
            wood_material("CrateBoardA", (0.66, 0.46, 0.29, 1)),
            wood_material("CrateBoardB", (0.70, 0.48, 0.30, 1)),
            wood_material("CrateBoardC", (0.59, 0.39, 0.26, 1)),
        )
        iron = metal_material("CrateIron")
        while len(obj.data.materials) < 5:
            obj.data.materials.append(woods[0])
        for i, material in enumerate((*woods, iron)):
            obj.data.materials[i] = material
        return
    mat = bpy.data.materials.new("Construction")
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    image = nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(str(path), check_existing=True)
    if path == wood_texture:
        tint = nodes.new("ShaderNodeMix")
        tint.data_type = "RGBA"
        tint.blend_type = "MULTIPLY"
        tint.inputs["Factor"].default_value = 1
        tint.inputs["B"].default_value = (0.66, 0.46, 0.29, 1)
        links.new(image.outputs["Color"], tint.inputs["A"])
        links.new(tint.outputs["Result"], shader.inputs["Base Color"])
    else:
        links.new(image.outputs["Color"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    if obj.data.materials:
        obj.data.materials[0] = mat
        if obj.name == "SM_Wood_Barrel" or (obj.data.materials and len(obj.data.materials) > 1):
            hoop = metal_material("Hoop")
            if len(obj.data.materials) > 1:
                obj.data.materials[1] = hoop
            else:
                obj.data.materials.append(hoop)
            if obj.name == "SM_Wood_Barrel" or len(obj.data.materials) > 2:
                cork = wood_material("Cork", (0.78, 0.64, 0.40, 1))
                if len(obj.data.materials) > 2:
                    obj.data.materials[2] = cork
                else:
                    obj.data.materials.append(cork)
    else:
        obj.data.materials.append(mat)


def frame_camera(obj):
    lo, hi = world_bounds(obj)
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


def setup_render(path):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 320
    scene.render.resolution_y = 240
    scene.render.film_transparent = True
    scene.render.filepath = str(path)
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"


def render_one(name):
    dest = out / f"{name}.png"
    if dest.exists() and dest.stat().st_size > 0:
        print("keep", name)
        return
    clear_scene()
    obj = import_mesh(name)
    if obj is None:
        return
    _, tex = mesh_source(name)
    if tex and tex.exists():
        paint(obj, tex)
    frame_camera(obj)
    setup_render(dest)
    bpy.ops.render.render(write_still=True)
    print("thumb", name)


out.mkdir(parents=True, exist_ok=True)
if not meshes:
    raise SystemExit("No mesh names after --")
for mesh in meshes:
    render_one(mesh)
print("thumbs complete", len(meshes))
