"""Run in Blender on the unmodified Animpic Lite collection. No file is saved over the source."""
from pathlib import Path

import bpy
from mathutils import Matrix, Vector


out = Path(__file__).resolve().parents[1] / "Game" / "Assets" / "Resources" / "Animpic"
names = [
    "SM_Workbench", "Bonfire_01", "SM_Camping_Axe", "SM_Log_laying",
    "SM_FIREWOOD_LAYING", "SM_Barrel_Closed_01_A", "SM_Pallet_01",
    "SM_Canister_01", "SM_Hammer", "Apple_01",
]
objects = [bpy.data.objects[name] for name in names]
out.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for obj in objects:
    # Bake the display rotation/scale and center each pivot at the bottom.
    mesh = obj.data.copy()
    mesh.transform(obj.matrix_world)
    lo, hi = (Vector(fn(v.co[i] for v in mesh.vertices) for i in range(3)) for fn in (min, max))
    mesh.transform(Matrix.Translation((-(lo.x + hi.x)/2, -(lo.y + hi.y)/2, -lo.z)))
    mesh.materials.clear()
    mesh.name = "Yard_" + obj.name
    obj.data = mesh
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    obj.select_set(True)
    print(obj.name, tuple(round(d, 3) for d in hi - lo))

bpy.data.images["DiffuseColor_Texture"].save(filepath=str(out / "Palette.png"))
bpy.ops.export_scene.fbx(
    filepath=str(out / "Props.fbx"), use_selection=True, object_types={"MESH"},
    apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
    bake_anim=False, add_leaf_bones=False, use_custom_props=False,
)
