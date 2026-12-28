"""Bake curated Collection #3 meshes for the visual test. Source extracts stay unchanged."""
from pathlib import Path
import shutil

import bpy
from mathutils import Matrix, Vector


root = Path(__file__).resolve().parents[1]
src = root / "assets" / "extracted" / "Collection3"
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival"

packs = {
    "Construction": {
        "folder": src / "POLY_SurvivalConstructionKit_Unity",
        "texture": "MainTexture.png",
        "meshes": [
            "SM_Wall_Lvl_1",
            "SM_Wall_Brick_Lvl_1",
            "SM_Concrete_Wall_Lvl_1",
            "SM_Concrete_Floor_Lvl_1",
            "SM_Wall_With_Door_With_Step",
            "SM_Window_Lvl_1",
            "SM_Floor_Lvl_1",
            "SM_Roof_Lvl_1",
            "SM_Pillar_01",
            "SM_Door_With_Step",
            "SM_Steps_Lvl_1",
            "SM_Casement",
            "SM_Wooden_Fence_01",
            "SM_Wooden_Fence_02",
            "SM_Wooden_Fence_03",
            "SM_Wood_Fence",
            "SM_Gate",
            "SM_Barrel_02",
            "SM_Bench",
            "SM_Barricades_01",
            "SM_Barricades_02",
            "SM_Barricades_03",
            "SM_Barricades_04",
            "SM_Barricades_05",
            "SM_Barricades_06",
            "SM_Barricades_07",
            "SM_Barricades_08",
            "SM_Barricades_09_B",
            "SM_Barricades_10_A",
            "SM_Barricades_11",
            "SM_Barricades_12",
            "SM_Barricades_13",
            "SM_Barricades_14",
            "SM_Barricades_15",
            "SM_Barricades_16",
            "SM_Bed",
            "SM_Bed_01",
            "SM_Bed_02",
            "SM_Mattress_A",
            "SM_Mattress_B",
            "SM_Workbench_01",
            "SM_Workbench_02",
            "SM_Box_01",
            "SM_Box_014",
            "SM_Box_02",
            "SM_Box_03_B",
            "SM_Box_04",
            "SM_Box_05_A",
            "SM_Box_06_A",
            "SM_Box_07_A",
            "SM_Bonfire_01",
            "SM_Bonfire_02",
            "SM_Bonfire_03",
            "SM_Bonfire_04",
            "SM_Pallet_01",
            "SM_Barrel",
            "SM_Bench_01",
            "SM_Bench_02",
            "SM_Bench_03",
            "SM_Bench_04",
            "SM_Bench_05",
            "SM_Sandbags_A",
            "SM_Sandbags_B",
            "SM_Cabinet_A",
            "SM_Cupboard",
            "SM_Dresser_A",
            "SM_Dresser_B",
            "SM_Floor_Cabinet_A",
            "SM_Floor_Cabinet_B",
            "SM_Food_Shelf_01",
            "SM_Food_Shelf_02",
            "SM_Bookshelf",
            "SM_Tool_Cabinet_01",
            "SM_Tool_Cabinet_02",
            "SM_Table_01",
            "SM_Table_02",
            "SM_Chair_01_A",
            "SM_Chair_01_B",
            "SM_Chair_02_A",
            "SM_Chair_02_B",
            "SM_Brazier",
            "SM_Lamp_01",
            "SM_Lamp_02",
            "SM_Lamp_03",
            "SM_Lamp_A",
        ],
    },
    "Kit": {
        "folder": src / "POLY_SurvivalKit_Unity",
        "texture": "Polygon_Texture.png",
        "meshes": [
            "Axe",
            "Claw_Hammer",
            "Bonfire_01",
            "Barrel_Closed_01",
            "Canister_01",
            "Apple_01",
            "Canned_food_A_01",
            "Backpack",
            "Bow",
            "Arrow",
            "Assembled_Tent_A",
            "Box",
            "Crowbar",
            "SM_Sleeping_Bag",
            "SM_Spear",
            "SM_Primitive_Spear",
            "Meat_01",
            "Meat_02",
            "Meat_03",
            "Bandage",
        ],
    },
    "Tools": {
        "folder": src / "POLY_SurvivalTools_Unity",
        "texture": "Polygon_Texture.png",
        "meshes": [
            "SM_Axe",
            "SM_Camping_Axe",
            "SM_Crowbar",
            "SM_Box_Warehouse",
            "SM_Bucket",
            "SM_FLASHLIGHT",
            "SM_DIESEL_GENERATOR",
        ],
    },
    "Melee": {
        "folder": src / "POLY_SurvivalMeleeWeapons_Unity",
        "texture": "MainTexture.png",
        "meshes": [
            "SM_Stone_Pickaxe",
            "SM_Stone_Hammer_01",
            "SM_Torch",
            "SM_Craft_Tool_Hatchet",
            "SM_Machete",
            "SM_Survival_Knife",
            "SM_Butcher_Cleaver",
            "SM_Axe",
        ],
    },
    "Weapons": {
        "folder": src / "POLY_MegaWeaponsKit_Unity",
        "texture": "Polygon_Texture.png",
        "meshes": [
            "SM_Hunting_Pistol",
            "SM_MagazineFor_Hunting_Pistol",
            "SM_Bullet_9_ONE",
            "SM_Hunting_Sniper_Rifle",
            "SM_Magazine_For_HuntingSniper_Rifle",
            "SM_Portable_Ammo_Box_01",
            "SM_Portable_Ammo_Box_02",
            "SM_Ammo_Box_Open",
            "SM_Ammo_Box_Closed",
            "SM_Ammo_Box_Large_Open",
            "SM_Ammo_Box_Wood_Open",
            "SM_Army_Pistol",
            "SM_Magazine_For_Army_Pistol",
            "SM_Civilian_Pistol",
            "SM_Magazine_For_Civilian_Pistol",
            "SM_Police_Gun",
            "SM_Magazine_For_Police_Gun",
            "SM_Revolver",
            "SM_Army_Shotgun",
            "SM_Police_Shotgun",
            "Modern_Pump_Action_Shotgun",
            "SM_Assault_Shotgun",
            "SM_Magazine_For_Assault_Shotgun",
            "SM_Army_Submachine_Gun",
            "SM_Magazine_For_Army_Submachine_Gun",
            "SM_Civilian_Submachine_Gun",
            "SM_Police_Submachine_Gun",
            "SM_Magazine_For_Police_Submachine_Gun",
            "SM_Special_Submachine_Gun",
            "SM_Magazine_For_Special_Submachine_Gun",
            "SM_Tactical_Submachine_Gun",
            "SM_Magazine_Tactical_Submachine_Gun",
            "SM_Assault_Rifle_5,45",
            "SM_Magazine_For_Assault_Rifle_5,45",
            "SM_Assault_Rifle_5,56",
            "SM_Magazine_For_Assault_Rifle_5,56",
            "Assault_Rifle_5.56_Prototype",
            "SM_Assault_Rifle_9x39",
            "SM_Magazine_For_SM_Assault_Rifle_9x39",
            "SM_Bulpam_Assault_Rifle",
            "SM_Magazine__For_Bulpam_Assault_Rifle",
            "SM_Army_Sniper_Rifle",
            "SM_Magazine_For_Army_Sniper_Rifle",
            "SM_Police_Sniper_Rifle",
            "SM_Magazine_For_Police_Sniper_Rifle",
            "SM_Scope_For_Police_Sniper_Rifle",
            "SM_High_Precision_Sniper_Rifle",
            "SM_Magazine_For_High_Precision_Sniper_Rifle",
            "SM_Large_Caliber_Sniper_Rifle",
            "SM_Magazine_For_Large_Caliber_Sniper_Rifle",
            "SM_Light_Machine_Gun",
            "SM_Heavy_Machine_Gun",
            "SM_Rocket_Launchers_01",
            "SM_Rocket_Launchers_02",
            "SM_Rocket_For_Rocket_Launchers_01",
            "SM_Combat_Axe",
            "SM_Combat_Knife",
            "SM_Flick_Knife",
            "SM_Karambit",
            "SM_Kukri",
            "SM_Machete",
            "SM_Throwing_Knife",
            "SM_Bayonet_Knife_5.45",
            "SM_Bayonet_Knife_5.56",
            "Sapper_Shovel_01",
            "Sapper_Shovel_02",
            "SM_Frag_Grenade",
            "SM_Smoke_Grenade",
            "SM_Stun_Grenade",
            "SM_Molotov_01",
            "SM_C_Four_01",
            "SM_Anti_Tank_Mine",
            "SM_Infantry_Mine",
            "SM_Bullet_0_380_ONE",
            "SM_Bullet_357_ONE",
            "SM_Bullet_45_ONE",
            "SM_Bullet_5_7_ONE",
            "SM_Bullet_5_56_FMJ_ONE",
            "SM_Bullet_7_62_54_FMG_ONE",
            "SM_Bullet_9_39_SPECIAL_CHUCK_FMJ_ONE",
            "SM_Bullet_300_ONE",
            "SM_Bullet_50_ONE",
            "SM_12_Buckshot",
            "SM_12_BULLET",
            "SM_Gun_Table_01",
            "SM_Gun_Table_02",
            "SM_Weapon_Stand_01",
            "SM_Weapon_Stand_02",
            "SM_Weapon_Stand_03",
            "SM_Gun_Cabinet",
        ],
    },
    "Food": {
        "folder": src / "POLY_SurvivalFood_Unity",
        "texture": "MainTexture.png",
        "meshes": ["SM_Canned_Meat", "SM_Apple_Raw", "SM_Boletus_Raw"],
    },
    "Medical": {
        "folder": src / "POLY_SurvivalMedicalKit_Unity",
        "texture": "Polygon_Texture.png",
        "meshes": ["SM_First_Aid_Kit", "SM_Med_Kit", "SM_Bandage", "SM_Medical_Bag"],
    },
    "Workshop": {
        "folder": src / "POLY-SurvivalWorkshop_Unity",
        "texture": "Polygon_Texture2.png",
        "meshes": [
            "SM_Workbench",
            "SM_Stove",
            "SM_Wooden_Box_A",
            "SM_Cooking_Table",
            "SM_Chair",
            "SM_Kettle",
        ],
    },
    "Vehicle": {
        "folder": src / "POLY_MegaVehicleKit_Unity",
        "texture": "NewPallet_v1.png",
        "meshes": ["Truck", "Car_01", "SM_Barriers_01", "SM_Concrete_block"],
    },
}


def world_bounds(obj):
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    lo = Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    hi = Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    return lo, hi


def bake_mesh(obj, name):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    lo, hi = world_bounds(obj)
    obj.data.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)))
    obj.name = name
    obj.data.name = name
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    print(name, tuple(round(d, 3) for d in (hi - lo)))
    return obj


out.mkdir(parents=True, exist_ok=True)
missing = []

for pack_name, pack in packs.items():
    texture = pack["folder"] / pack["texture"]
    if not texture.exists():
        missing.append(str(texture))
        continue
    shutil.copy2(texture, out / f"{pack_name}.png")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    exported = []
    for mesh_name in pack["meshes"]:
        fbx = pack["folder"] / f"{mesh_name}.fbx"
        if not fbx.exists():
            missing.append(str(fbx))
            continue
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=str(fbx))
        imported = [obj for obj in bpy.data.objects if obj not in before and obj.type == "MESH"]
        if not imported:
            missing.append(str(fbx) + ":no-mesh")
            continue
        bpy.ops.object.select_all(action="DESELECT")
        for obj in imported:
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        bpy.context.view_layer.objects.active = imported[0]
        if len(imported) > 1:
            bpy.ops.object.join()
        exported.append(bake_mesh(bpy.context.view_layer.objects.active, mesh_name))
        keep = set(exported)
        for obj in list(bpy.data.objects):
            if obj not in keep:
                bpy.data.objects.remove(obj, do_unlink=True)
    if not exported:
        continue
    bpy.ops.object.select_all(action="DESELECT")
    for obj in exported:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = exported[0]
    bpy.ops.export_scene.fbx(
        filepath=str(out / f"{pack_name}.fbx"),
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
    print("exported", pack_name, len(exported))

# Character stays a skinned mesh so the bind pose can be shown without the customizer.
# Locomotion clips are authored afterwards by tools/animate_character.py.
char_src = src / "POLY-Survival_Character"
char_out = out / "Character"
char_out.mkdir(parents=True, exist_ok=True)
for name in ("Male_Survival_Unity_SK.fbx", "SM_Backpack_01A.fbx", "T_Main_A.png", "T_Main_B.png", "T_Main_C.png"):
    path = char_src / name
    if not path.exists():
        missing.append(str(path))
        continue
    shutil.copy2(path, char_out / name)
    print("copied", name)

if missing:
    raise SystemExit("Survival export missing: " + "; ".join(missing))
print("survival export complete")
