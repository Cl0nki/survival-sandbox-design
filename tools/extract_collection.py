"""Extract a curated Collection #3 subset from local unitypackages. Sources stay unchanged."""
from pathlib import Path
import tarfile

root = Path(__file__).resolve().parents[1]
packages = root / "assets" / "POLY_Collection3"
out = root / "assets" / "extracted" / "Collection3"

jobs = {
    "POLY_SurvivalConstructionKit_Unity.unitypackage": [
        "Textures/MainTexture.png",
        "WoodWall/SM_Wall_Lvl_1.fbx",
        "WoodWall/SM_Wall_Brick_Lvl_1.fbx",
        "BetonWall/SM_Concrete_Wall_Lvl_1.fbx",
        "BetonWall/SM_Concrete_Floor_Lvl_1.fbx",
        "WoodWall/SM_Wall_With_Door_With_Step.fbx",
        "WoodWall/SM_Window_Lvl_1.fbx",
        "WoodWall/SM_Floor_Lvl_1.fbx",
        "WoodWall/SM_Roof_Lvl_1.fbx",
        "WoodWall/SM_Pillar_01.fbx",
        "WoodWall/SM_Door_With_Step.fbx",
        "WoodWall/SM_Steps_Lvl_1.fbx",
        "WoodWall/SM_Casement.fbx",
        "Other/SM_Wooden_Fence_01.fbx",
        "Other/SM_Wooden_Fence_02.fbx",
        "Other/SM_Wooden_Fence_03.fbx",
        "Other/SM_Wood_Fence.fbx",
        "Other/SM_Gate.fbx",
        "Other/SM_Barrel_02.fbx",
        "Other/SM_Bench.fbx",
        "Other/SM_Barricades_01.fbx",
        "Other/SM_Barricades_02.fbx",
        "Other/SM_Barricades_03.fbx",
        "Other/SM_Barricades_04.fbx",
        "Other/SM_Barricades_05.fbx",
        "Other/SM_Barricades_06.fbx",
        "Other/SM_Barricades_07.fbx",
        "Other/SM_Barricades_08.fbx",
        "Other/SM_Barricades_09_B.fbx",
        "Other/SM_Barricades_10_A.fbx",
        "Other/SM_Barricades_11.fbx",
        "Other/SM_Barricades_12.fbx",
        "Other/SM_Barricades_13.fbx",
        "Other/SM_Barricades_14.fbx",
        "Other/SM_Barricades_15.fbx",
        "Other/SM_Barricades_16.fbx",
        "Props/SM_Bed.fbx",
        "Props/SM_Bed_01.fbx",
        "Props/SM_Bed_02.fbx",
        "Props/SM_Mattress_A.fbx",
        "Props/SM_Mattress_B.fbx",
        "Props/SM_Workbench_01.fbx",
        "Props/SM_Workbench_02.fbx",
        "Props/SM_Box_01.fbx",
        "Props/SM_Box_014.fbx",
        "Props/SM_Box_02.fbx",
        "Props/SM_Box_03_B.fbx",
        "Props/SM_Box_04.fbx",
        "Props/SM_Box_05_A.fbx",
        "Props/SM_Box_06_A.fbx",
        "Props/SM_Box_07_A.fbx",
        "Props/SM_Bonfire_01.fbx",
        "Props/SM_Bonfire_02.fbx",
        "Props/SM_Bonfire_03.fbx",
        "Props/SM_Bonfire_04.fbx",
        "Props/SM_Pallet_01.fbx",
        "Props/SM_Barrel.fbx",
        "Props/SM_Bench_01.fbx",
        "Props/SM_Bench_02.fbx",
        "Props/SM_Bench_03.fbx",
        "Props/SM_Bench_04.fbx",
        "Props/SM_Bench_05.fbx",
        "Props/SM_Sandbags_A.fbx",
        "Props/SM_Sandbags_B.fbx",
        "Props/SM_Cabinet_A.fbx",
        "Props/SM_Cupboard.fbx",
        "Props/SM_Dresser_A.fbx",
        "Props/SM_Dresser_B.fbx",
        "Props/SM_Floor_Cabinet_A.fbx",
        "Props/SM_Floor_Cabinet_B.fbx",
        "Props/SM_Food_Shelf_01.fbx",
        "Props/SM_Food_Shelf_02.fbx",
        "Props/SM_Bookshelf.fbx",
        "Props/SM_Tool_Cabinet_01.fbx",
        "Props/SM_Tool_Cabinet_02.fbx",
        "Props/SM_Table_01.fbx",
        "Props/SM_Table_02.fbx",
        "Props/SM_Chair_01_A.fbx",
        "Props/SM_Chair_01_B.fbx",
        "Props/SM_Chair_02_A.fbx",
        "Props/SM_Chair_02_B.fbx",
        "Props/SM_Brazier.fbx",
        "Props/SM_Lamp_01.fbx",
        "Props/SM_Lamp_02.fbx",
        "Props/SM_Lamp_03.fbx",
        "Props/SM_Lamp_A.fbx",
    ],
    "POLY_SurvivalKit_Unity.unitypackage": [
        "Textures/Polygon_Texture.png",
        "Models/Axe.fbx",
        "Models/Claw_Hammer.fbx",
        "Models/Bonfire_01.fbx",
        "Models/Barrel_Closed_01.fbx",
        "Models/Canister_01.fbx",
        "Models/Apple_01.fbx",
        "Models/Canned_food_A_01.fbx",
        "Models/Backpack.fbx",
        "Models/Bow.fbx",
        "Models/Arrow.fbx",
        "Models/Assembled_Tent_A.fbx",
        "Models/Box.fbx",
        "Models/Crowbar.fbx",
        "Models/New/SM_Sleeping_Bag.fbx",
        "Models/New/SM_Spear.fbx",
        "Models/New/SM_Primitive_Spear.fbx",
        "Models/Meat_01.fbx",
        "Models/Meat_02.fbx",
        "Models/Meat_03.fbx",
        "Models/Bandage.fbx",
    ],
    "POLY_SurvivalTools_Unity.unitypackage": [
        "Textures/Polygon_Texture.png",
        "Models/SM_Axe.fbx",
        "Models/SM_Camping_Axe.fbx",
        "Models/SM_Crowbar.fbx",
        "Models/SM_Box_Warehouse.fbx",
        "Models/SM_Bucket.fbx",
        "Models/SM_FLASHLIGHT.fbx",
        "Models/SM_DIESEL_GENERATOR.fbx",
    ],
    "POLY_SurvivalMeleeWeapons_Unity.unitypackage": [
        "Textures/MainTexture.png",
        "Models/SM_Stone_Pickaxe.fbx",
        "Models/SM_Stone_Hammer_01.fbx",
        "Models/SM_Torch.fbx",
        "Models/SM_Craft_Tool_Hatchet.fbx",
        "Models/SM_Machete.fbx",
        "Models/SM_Survival_Knife.fbx",
        "Models/SM_Butcher_Cleaver.fbx",
        "Models/SM_Axe.fbx",
    ],
    "POLY_SurvivalFood_Unity.unitypackage": [
        "Textures/MainTexture.png",
        "Models/SM_Canned_Meat.fbx",
        "Models/SM_Apple_Raw.fbx",
        "Models/SM_Boletus_Raw.fbx",
    ],
    "POLY_SurvivalMedicalKit_Unity.unitypackage": [
        "Textures/Polygon_Texture.png",
        "Models/SM_First_Aid_Kit.fbx",
        "Models/SM_Med_Kit.fbx",
        "Models/SM_Bandage.fbx",
        "Models/SM_Medical_Bag.fbx",
    ],
    "POLY-SurvivalWorkshop_Unity.unitypackage": [
        "Textures/Polygon_Texture2.png",
        "Models/Interiors/SM_Workbench.fbx",
        "Models/Addons/SM_Stove.fbx",
        "Models/Interiors/SM_Wooden_Box_A.fbx",
        "Models/Interiors/SM_Cooking_Table.fbx",
        "Models/Interiors/SM_Chair.fbx",
        "Models/Items/SM_Kettle.fbx",
    ],
    "POLY_MegaVehicleKit_Unity.unitypackage": [
        "Textures/NewPallet_v1.png",
        "Models/Truck.fbx",
        "Models/Car_01.fbx",
        "Models/Barriers/SM_Barriers_01.fbx",
        "Models/Barriers/SM_Concrete_block.fbx",
    ],
    "POLY_MegaWeaponsKit_Unity.unitypackage": [
        "Textures/Polygon_Texture.png",
        "Models/SM_Hunting_Pistol.fbx",
        "Models/SM_MagazineFor_Hunting_Pistol.fbx",
        "Models/AdditionalAmmo/SM_Bullet_9_ONE.fbx",
        "Models/SM_Hunting_Sniper_Rifle.fbx",
        "Models/SM_Magazine_For_HuntingSniper_Rifle.fbx",
        "Models/SM_Portable_Ammo_Box_01.fbx",
    ],
    "POLY-Survival_Character.unitypackage": [
        "Meshes/Male_Survival_Unity_SK.fbx",
        "Meshes/SM_Backpack_01A.fbx",
        "Textures/T_Main_A.png",
        "Textures/T_Main_B.png",
        "Textures/T_Main_C.png",
    ],
}


def matches(path, suffix):
    return path.replace("\\", "/").endswith(suffix)


missing = []
for package_name, suffixes in jobs.items():
    package = packages / package_name
    if not package.exists():
        missing.append(str(package))
        continue
    wanted = {suffix: None for suffix in suffixes}
    with tarfile.open(package, "r:*") as tar:
        members = {member.name: member for member in tar.getmembers()}
        pathnames = {}
        for name, member in members.items():
            if name.endswith("pathname"):
                handle = tar.extractfile(member)
                if handle:
                    pathnames[name.split("/")[0]] = handle.read().decode("utf-8", "replace").splitlines()[0]
        for guid, path in pathnames.items():
            for suffix in suffixes:
                if matches(path, suffix):
                    asset = members.get(f"{guid}/asset")
                    if asset is None:
                        continue
                    dest = out / package_name.replace(".unitypackage", "") / Path(path).name
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    dest.write_bytes(tar.extractfile(asset).read())
                    wanted[suffix] = dest
                    print("extracted", dest.relative_to(root), dest.stat().st_size)
    for suffix, dest in wanted.items():
        if dest is None:
            missing.append(f"{package_name}:{suffix}")

if missing:
    raise SystemExit("Missing collection assets: " + "; ".join(missing))
print("extracted curated Collection #3 subset")
