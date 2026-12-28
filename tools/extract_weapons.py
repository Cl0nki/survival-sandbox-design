"""Extract Mega Weapons Kit meshes used by the shooting range. Sources stay unchanged."""
from pathlib import Path
import tarfile

root = Path(__file__).resolve().parents[1]
package = root / "assets" / "POLY_Collection3" / "POLY_MegaWeaponsKit_Unity.unitypackage"
out = root / "assets" / "extracted" / "Collection3" / "POLY_MegaWeaponsKit_Unity"

WANTED = [
    "Textures/Polygon_Texture.png",
    "Models/SM_Hunting_Pistol.fbx",
    "Models/SM_MagazineFor_Hunting_Pistol.fbx",
    "Models/SM_Hunting_Sniper_Rifle.fbx",
    "Models/SM_Magazine_For_HuntingSniper_Rifle.fbx",
    "Models/SM_Portable_Ammo_Box_01.fbx",
    "Models/SM_Portable_Ammo_Box_02.fbx",
    "Models/SM_Ammo_Box_Open.fbx",
    "Models/SM_Ammo_Box_Closed.fbx",
    "Models/SM_Ammo_Box_Large_Open.fbx",
    "Models/SM_Ammo_Box_Wood_Open.fbx",
    "Models/AdditionalAmmo/SM_Bullet_9_ONE.fbx",
    "Models/SM_Army_Pistol.fbx",
    "Models/SM_Magazine_For_Army_Pistol.fbx",
    "Models/SM_Civilian_Pistol.fbx",
    "Models/SM_Magazine_For_Civilian_Pistol.fbx",
    "Models/SM_Police_Gun.fbx",
    "Models/SM_Magazine_For_Police_Gun.fbx",
    "Models/SM_Revolver.fbx",
    "Models/SM_Army_Shotgun.fbx",
    "Models/SM_Police_Shotgun.fbx",
    "Models/Modern_Pump_Action_Shotgun.fbx",
    "Models/SM_Assault_Shotgun.fbx",
    "Models/SM_Magazine_For_Assault_Shotgun.fbx",
    "Models/SM_Army_Submachine_Gun.fbx",
    "Models/SM_Magazine_For_Army_Submachine_Gun.fbx",
    "Models/SM_Civilian_Submachine_Gun.fbx",
    "Models/SM_Police_Submachine_Gun.fbx",
    "Models/SM_Magazine_For_Police_Submachine_Gun.fbx",
    "Models/SM_Special_Submachine_Gun.fbx",
    "Models/SM_Magazine_For_Special_Submachine_Gun.fbx",
    "Models/SM_Tactical_Submachine_Gun.fbx",
    "Models/SM_Magazine_Tactical_Submachine_Gun.fbx",
    "Models/SM_Assault_Rifle_5,45.fbx",
    "Models/SM_Magazine_For_Assault_Rifle_5,45.fbx",
    "Models/SM_Assault_Rifle_5,56.fbx",
    "Models/SM_Magazine_For_Assault_Rifle_5,56.fbx",
    "Models/Assault_Rifle_5.56_Prototype.fbx",
    "Models/SM_Assault_Rifle_9x39.fbx",
    "Models/SM_Magazine_For_SM_Assault_Rifle_9x39.fbx",
    "Models/SM_Bulpam_Assault_Rifle.fbx",
    "Models/SM_Magazine__For_Bulpam_Assault_Rifle.fbx",
    "Models/SM_Army_Sniper_Rifle.fbx",
    "Models/SM_Magazine_For_Army_Sniper_Rifle.fbx",
    "Models/SM_Police_Sniper_Rifle.fbx",
    "Models/SM_Magazine_For_Police_Sniper_Rifle.fbx",
    "Models/SM_Scope_For_Police_Sniper_Rifle.fbx",
    "Models/SM_High_Precision_Sniper_Rifle.fbx",
    "Models/SM_Magazine_For_High_Precision_Sniper_Rifle.fbx",
    "Models/SM_Large_Caliber_Sniper_Rifle.fbx",
    "Models/SM_Magazine_For_Large_Caliber_Sniper_Rifle.fbx",
    "Models/SM_Light_Machine_Gun.fbx",
    "Models/SM_Heavy_Machine_Gun.fbx",
    "Models/SM_Rocket_Launchers_01.fbx",
    "Models/SM_Rocket_Launchers_02.fbx",
    "Models/SM_Rocket_For_Rocket_Launchers_01.fbx",
    "Models/SM_Combat_Axe.fbx",
    "Models/SM_Combat_Knife.fbx",
    "Models/SM_Flick_Knife.fbx",
    "Models/SM_Karambit.fbx",
    "Models/SM_Kukri.fbx",
    "Models/SM_Machete.fbx",
    "Models/SM_Throwing_Knife.fbx",
    "Models/SM_Bayonet_Knife_5.45.fbx",
    "Models/SM_Bayonet_Knife_5.56.fbx",
    "Models/Sapper_Shovel_01.fbx",
    "Models/Sapper_Shovel_02.fbx",
    "Models/SM_Frag_Grenade.fbx",
    "Models/SM_Smoke_Grenade.fbx",
    "Models/SM_Stun_Grenade.fbx",
    "Models/SM_Molotov_01.fbx",
    "Models/SM_C_Four_01.fbx",
    "Models/SM_Anti_Tank_Mine.fbx",
    "Models/SM_Infantry_Mine.fbx",
    "Models/AdditionalAmmo/SM_Bullet_0_380_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_357_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_45_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_5_7_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_5_56_FMJ_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_7_62_54_FMG_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_9_39_SPECIAL_CHUCK_FMJ_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_300_ONE.fbx",
    "Models/AdditionalAmmo/SM_Bullet_50_ONE.fbx",
    "Models/AdditionalAmmo/SM_12_Buckshot.fbx",
    "Models/AdditionalAmmo/SM_12_BULLET.fbx",
    "Models/SM_Gun_Table_01.fbx",
    "Models/SM_Gun_Table_02.fbx",
    "Models/SM_Weapon_Stand_01.fbx",
    "Models/SM_Weapon_Stand_02.fbx",
    "Models/SM_Weapon_Stand_03.fbx",
    "Models/SM_Gun_Cabinet.fbx",
]


def matches(path, suffix):
    return path.replace("\\", "/").endswith(suffix)


if not package.exists():
    raise SystemExit("Missing " + str(package))

out.mkdir(parents=True, exist_ok=True)
wanted = {suffix: None for suffix in WANTED}
with tarfile.open(package, "r:*") as tar:
    members = {member.name: member for member in tar.getmembers()}
    pathnames = {}
    for name, member in members.items():
        if name.endswith("pathname"):
            handle = tar.extractfile(member)
            if handle:
                pathnames[name.split("/")[0]] = handle.read().decode("utf-8", "replace").splitlines()[0]
    for guid, path in pathnames.items():
        for suffix in WANTED:
            if matches(path, suffix):
                asset = members.get(f"{guid}/asset")
                if asset is None:
                    continue
                dest = out / Path(path).name
                dest.write_bytes(tar.extractfile(asset).read())
                wanted[suffix] = dest
                print("extracted", dest.relative_to(root), dest.stat().st_size)

missing = [suffix for suffix, dest in wanted.items() if dest is None]
if missing:
    raise SystemExit("Missing weapon assets: " + "; ".join(missing))
print("extracted", len(WANTED), "weapon kit files")
