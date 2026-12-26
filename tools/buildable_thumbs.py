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
texture = src / "MainTexture.png"
kit_texture = kit / "Polygon_Texture.png"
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
    bpy.context.view_layer.objects.active = imported[0]
    if len(imported) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    lo, hi = world_bounds(obj)
    obj.location -= Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    bpy.context.view_layer.update()
    return obj


def paint(obj, path):
    mat = bpy.data.materials.new("Construction")
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    image = nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(str(path), check_existing=True)
    links.new(image.outputs["Color"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    if obj.data.materials:
        obj.data.materials[0] = mat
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
