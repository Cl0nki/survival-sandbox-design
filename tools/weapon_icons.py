"""Render inventory icons from the local Mega Weapons Kit meshes.

blender --background --python tools/weapon_icons.py
"""
from pathlib import Path
import bpy
from mathutils import Vector

root = Path(__file__).resolve().parents[1]
src = root / "assets" / "extracted" / "Collection3" / "POLY_MegaWeaponsKit_Unity"
tex = src / "Polygon_Texture.png"
out = root / "Game" / "Assets" / "Resources" / "WoodlandItems"

ICONS = {
    "Pistol": "SM_Hunting_Pistol",
    "Bullet": "SM_Bullet_9_ONE",
    "Rifle": "SM_Hunting_Sniper_Rifle",
    "RifleRound": "SM_Bullet_7_62_54_FMG_ONE",
    "ArmyPistol": "SM_Army_Pistol",
    "CivilianPistol": "SM_Civilian_Pistol",
    "PolicePistol": "SM_Police_Gun",
    "Revolver": "SM_Revolver",
    "ArmyShotgun": "SM_Army_Shotgun",
    "PoliceShotgun": "SM_Police_Shotgun",
    "PumpShotgun": "Modern_Pump_Action_Shotgun",
    "AssaultShotgun": "SM_Assault_Shotgun",
    "ArmySmg": "SM_Army_Submachine_Gun",
    "CivilianSmg": "SM_Civilian_Submachine_Gun",
    "PoliceSmg": "SM_Police_Submachine_Gun",
    "SpecialSmg": "SM_Special_Submachine_Gun",
    "TacticalSmg": "SM_Tactical_Submachine_Gun",
    "Rifle545": "SM_Assault_Rifle_5,45",
    "Rifle556": "SM_Assault_Rifle_5,56",
    "Rifle556Proto": "Assault_Rifle_5.56_Prototype",
    "Rifle939": "SM_Assault_Rifle_9x39",
    "Bullpup": "SM_Bulpam_Assault_Rifle",
    "ArmySniper": "SM_Army_Sniper_Rifle",
    "PoliceSniper": "SM_Police_Sniper_Rifle",
    "PrecisionSniper": "SM_High_Precision_Sniper_Rifle",
    "HeavySniper": "SM_Large_Caliber_Sniper_Rifle",
    "Lmg": "SM_Light_Machine_Gun",
    "Hmg": "SM_Heavy_Machine_Gun",
    "RocketLauncher": "SM_Rocket_Launchers_01",
    "RocketLauncherB": "SM_Rocket_Launchers_02",
    "CombatAxe": "SM_Combat_Axe",
    "CombatKnife": "SM_Combat_Knife",
    "FlickKnife": "SM_Flick_Knife",
    "Karambit": "SM_Karambit",
    "Kukri": "SM_Kukri",
    "Machete": "SM_Machete",
    "ThrowingKnife": "SM_Throwing_Knife",
    "Bayonet545": "SM_Bayonet_Knife_5.45",
    "Bayonet556": "SM_Bayonet_Knife_5.56",
    "SapperShovel": "Sapper_Shovel_01",
    "SapperShovelB": "Sapper_Shovel_02",
    "FragGrenade": "SM_Frag_Grenade",
    "SmokeGrenade": "SM_Smoke_Grenade",
    "StunGrenade": "SM_Stun_Grenade",
    "Molotov": "SM_Molotov_01",
    "C4": "SM_C_Four_01",
    "AntiTankMine": "SM_Anti_Tank_Mine",
    "InfantryMine": "SM_Infantry_Mine",
    "Rocket": "SM_Rocket_For_Rocket_Launchers_01",
    "Ammo380": "SM_Bullet_0_380_ONE",
    "Ammo357": "SM_Bullet_357_ONE",
    "Ammo45": "SM_Bullet_45_ONE",
    "Ammo57": "SM_Bullet_5_7_ONE",
    "Ammo545": "SM_Bullet_5_56_FMJ_ONE",
    "Ammo556": "SM_Bullet_5_56_FMJ_ONE",
    "Ammo762": "SM_Bullet_7_62_54_FMG_ONE",
    "Ammo939": "SM_Bullet_9_39_SPECIAL_CHUCK_FMJ_ONE",
    "Ammo300": "SM_Bullet_300_ONE",
    "Ammo50": "SM_Bullet_50_ONE",
    "Buckshot": "SM_12_Buckshot",
    "Slug": "SM_12_BULLET",
    "MagPistol": "SM_MagazineFor_Hunting_Pistol",
    "MagRifle": "SM_Magazine_For_HuntingSniper_Rifle",
    "MagArmyPistol": "SM_Magazine_For_Army_Pistol",
    "MagCivilianPistol": "SM_Magazine_For_Civilian_Pistol",
    "MagPolicePistol": "SM_Magazine_For_Police_Gun",
    "MagAssaultShotgun": "SM_Magazine_For_Assault_Shotgun",
    "MagArmySmg": "SM_Magazine_For_Army_Submachine_Gun",
    "MagPoliceSmg": "SM_Magazine_For_Police_Submachine_Gun",
    "MagSpecialSmg": "SM_Magazine_For_Special_Submachine_Gun",
    "MagTacticalSmg": "SM_Magazine_Tactical_Submachine_Gun",
    "MagRifle545": "SM_Magazine_For_Assault_Rifle_5,45",
    "MagRifle556": "SM_Magazine_For_Assault_Rifle_5,56",
    "MagRifle939": "SM_Magazine_For_SM_Assault_Rifle_9x39",
    "MagBullpup": "SM_Magazine__For_Bulpam_Assault_Rifle",
    "MagArmySniper": "SM_Magazine_For_Army_Sniper_Rifle",
    "MagPoliceSniper": "SM_Magazine_For_Police_Sniper_Rifle",
    "MagPrecisionSniper": "SM_Magazine_For_High_Precision_Sniper_Rifle",
    "MagHeavySniper": "SM_Magazine_For_Large_Caliber_Sniper_Rifle",
}


def world_bounds(obj):
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    lo = Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    hi = Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    return lo, hi


def paint(obj):
    mat = bpy.data.materials.new("Kit")
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    shader = nodes.new("ShaderNodeBsdfPrincipled")
    shader.inputs["Roughness"].default_value = 0.45
    image = nodes.new("ShaderNodeTexImage")
    image.image = bpy.data.images.load(str(tex), check_existing=True)
    links.new(image.outputs["Color"], shader.inputs["Base Color"])
    links.new(shader.outputs["BSDF"], output.inputs["Surface"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def render(name, mesh):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(src / f"{mesh}.fbx"))
    meshes = [obj for obj in bpy.data.objects if obj.type == "MESH"]
    if not meshes:
        raise SystemExit("missing mesh " + mesh)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        paint(obj)
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for obj in meshes:
        a, b = world_bounds(obj)
        lo = Vector((min(lo.x, a.x), min(lo.y, a.y), min(lo.z, a.z)))
        hi = Vector((max(hi.x, b.x), max(hi.y, b.y), max(hi.z, b.z)))
    center = (lo + hi) / 2
    size = max((hi - lo).x, (hi - lo).y, (hi - lo).z, 0.02)
    cam_data = bpy.data.cameras.new("Cam")
    cam_data.lens = 55
    cam_data.clip_start = 0.0001
    cam_data.clip_end = 100
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    bpy.context.scene.camera = cam
    direction = Vector((1.15, -1.55, 0.85)).normalized()
    cam.location = center + direction * size * 2.15
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    for energy, rotation in ((6.5, (0.85, 0.15, 0.55)), (2.4, (0.35, -0.9, -2.1)), (1.6, (-0.6, 0.4, 2.4))):
        light_data = bpy.data.lights.new("Lamp", "SUN")
        light_data.energy = energy
        light = bpy.data.objects.new("Lamp", light_data)
        light.rotation_euler = rotation
        bpy.context.scene.collection.objects.link(light)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 256
    scene.render.resolution_y = 256
    scene.render.film_transparent = True
    scene.render.filepath = str(out / f"{name}.png")
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    bpy.ops.render.render(write_still=True)
    print("icon", name)


out.mkdir(parents=True, exist_ok=True)
only = []
if "--" in __import__("sys").argv:
    only = __import__("sys").argv[__import__("sys").argv.index("--") + 1 :]
for name, mesh in ICONS.items():
    if only and name not in only:
        continue
    render(name, mesh)
print("icons", len(only) if only else len(ICONS))
