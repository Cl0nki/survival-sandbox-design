"""Add shooting-range firearm cues to the local sound bank."""
import json
from pathlib import Path

path = Path(__file__).resolve().parents[1] / "Game" / "Assets" / "Resources" / "WoodlandSoundBank.json"
bank = json.loads(path.read_text(encoding="utf-8"))
clips = {clip["id"] for clip in bank["clips"]}
cues = {cue["id"] for cue in bank["cues"]}


def add_clip(ident, rel):
    if ident in clips:
        return
    bank["clips"].append({"id": ident, "pack": "Military_Sound_FX.zip", "path": rel})
    clips.add(ident)


def add_cue(ident, title, hint, clip_ids, volume, pitch, rng):
    if ident in cues:
        return
    bank["cues"].append({
        "id": ident, "title": title, "group": "Kampf", "hint": hint, "search": ident.lower(),
        "clips": clip_ids, "volume": volume, "pitch": pitch, "pitchSpread": 0.03, "volumeSpread": 0.04,
        "start": 0, "length": 0, "spatial": True, "range": rng, "loop": False
    })
    cues.add(ident)


pairs = [
    ("ShotgunShot", "Military_Sound_FX/Weapons/Gunshots/Shotgun_Shot_v1.wav"),
    ("ShotgunShot2", "Military_Sound_FX/Weapons/Gunshots/Shotgun_Shot_v2.wav"),
    ("ShotgunShot3", "Military_Sound_FX/Weapons/Gunshots/Shotgun_Shot_v3.wav"),
    ("ShotgunPump", "Military_Sound_FX/Weapons/Weapon_Actions/Shotgun_Reload_v1.wav"),
    ("SmgShot", "Military_Sound_FX/Weapons/Gunshots/SMG_One_Shot_v1.wav"),
    ("SmgShot2", "Military_Sound_FX/Weapons/Gunshots/SMG_One_Shot_v3.wav"),
    ("SmgShot3", "Military_Sound_FX/Weapons/Gunshots/SMG_One_Shot_v4.wav"),
    ("AssaultShot", "Military_Sound_FX/Weapons/Gunshots/Assault_Rifle_One_Shot_v1.wav"),
    ("AssaultShot2", "Military_Sound_FX/Weapons/Gunshots/Assault_Rifle_One_Shot_v2.wav"),
    ("AssaultShot3", "Military_Sound_FX/Weapons/Gunshots/Assault_Rifle_One_Shot_v3.wav"),
    ("MgShot", "Military_Sound_FX/Weapons/Gunshots/Machine_Gun_Burst_Shot_short_v1.wav"),
    ("MgShot2", "Military_Sound_FX/Weapons/Gunshots/Machine_Gun_Burst_Shot_short_v3.wav"),
    ("RocketShot", "Military_Sound_FX/Weapons/Gunshots/Rocket_Launcher_Shot_v1.wav"),
    ("RocketShot2", "Military_Sound_FX/Weapons/Gunshots/Rocket_Launcher_Shot_v2.wav"),
    ("PistolShot3", "Military_Sound_FX/Weapons/Gunshots/Pistol_Shot_v3.wav"),
    ("PistolShot4", "Military_Sound_FX/Weapons/Gunshots/Pistol_Shot_v4.wav"),
    ("RifleShot3", "Military_Sound_FX/Weapons/Gunshots/Sniper_Rifle_v3.wav"),
    ("ExplosionClip", "Military_Sound_FX/Ambience/Distant_Artillery_one-shot_v1.wav"),
    ("ExplosionClip2", "Military_Sound_FX/Ambience/Distant_Artillery_one-shot_v2.wav"),
]
for ident, rel in pairs:
    add_clip(ident, rel)

add_cue("ShotgunShot", "Schrotschuss", "Schrotflinte feuert", ["ShotgunShot", "ShotgunShot2", "ShotgunShot3"], 0.9, 0.96, 56)
add_cue("ShotgunPump", "Schrot repetieren", "Vorderschaft der Schrotflinte", ["ShotgunPump"], 0.5, 1.0, 16)
add_cue("SmgShot", "MP-Schuss", "Maschinenpistole feuert", ["SmgShot", "SmgShot2", "SmgShot3"], 0.78, 1.06, 46)
add_cue("AssaultShot", "Sturmgewehrschuss", "Sturmgewehr feuert", ["AssaultShot", "AssaultShot2", "AssaultShot3"], 0.84, 1.0, 58)
add_cue("MgShot", "MG-Schuss", "Maschinengewehr feuert", ["MgShot", "MgShot2"], 0.88, 0.94, 64)
add_cue("RocketShot", "Raketenstart", "Raketenwerfer feuert", ["RocketShot", "RocketShot2"], 0.92, 0.98, 72)
add_cue("Explosion", "Explosion", "Granate, Mine oder Rakete detoniert", ["ExplosionClip", "ExplosionClip2"], 0.9, 1.0, 70)
add_cue("SmokeBurst", "Rauchgranate", "Rauch breitet sich aus", ["ExplosionClip2"], 0.45, 1.2, 36)
add_cue("StunBurst", "Blendgranate", "Blendgranate knallt", ["PistolShot4"], 0.7, 1.3, 40)

for cue in bank["cues"]:
    if cue["id"] == "PistolShot":
        cue["clips"] = ["PistolShot", "PistolShot2", "PistolShot3", "PistolShot4"]
    if cue["id"] == "RifleShot":
        cue["clips"] = ["RifleShot", "RifleShot2", "RifleShot3"]

path.write_text(json.dumps(bank, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print("bank updated", len(bank["clips"]), "clips", len(bank["cues"]), "cues")
