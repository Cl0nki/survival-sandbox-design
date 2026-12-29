"""Export a curated Nature Pack subset for the visual test. Source files stay unchanged."""
from pathlib import Path
import shutil

import bpy
import numpy as np
from mathutils import Matrix, Vector


root = Path(__file__).resolve().parents[1]
src = root / "assets" / "POLY_NaturePack_Blender" / "BlenderData"
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Nature"
models = src / "Models"

jobs = [
    (models / "Trees" / "Pine" / "SM_Pine_LOD.fbx", ("Pine_LOD1", "SM_Pine_LOD1"), "Pine"),
    (models / "Trees" / "Pine" / "SM_Pine_LOD.fbx", ("Pine_LOD2", "SM_Pine_LOD2"), "PineFar"),
    (models / "Trees" / "Spruce" / "SM_Spruce_LOD.fbx", ("Spruce_LOD1", "SM_Big_Spruce_LOD1"), "Spruce"),
    (models / "Trees" / "SM_Small_Spruce_01_LOD.fbx", ("Small_Spruce_01_LOD1", "SM_Small_Spruce_01_LOD1"), "SmallSpruce"),
    (models / "Trees" / "Birch" / "Birch_01" / "SM_Birch_LOD.fbx", ("Birch_01_LOD1", "SM_Birch_01_LOD1"), "Birch"),
    (models / "Trees" / "Oak" / "SM_Oak_LOD.fbx", ("Oak_LOD1", "SM_Oak_LOD1"), "Oak"),
    (models / "Rock_Part_01" / "SM_Small_Rock_Round_01.fbx", ("SM_Small_Rock_Round_01",), "RockSmallA"),
    (models / "Rock_Part_01" / "SM_Small_Rock_Round_04.fbx", ("SM_Small_Rock_Round_04",), "RockSmallB"),
    (models / "Rock_Part_01" / "SM_Medium_Rock_Round_01.fbx", ("SM_Medium_Rock_Round_01",), "RockMedium"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Round_01.fbx", ("SM_Large_Rock_Round_01",), "RockLarge"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Round_07.fbx", ("SM_Large_Rock_Round_07",), "MeadowRockBoulder"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Round_04.fbx", ("SM_Large_Rock_Round_04",), "MeadowRockUpright"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Layered_06.fbx", ("SM_Large_Rock_Layered_06",), "MeadowRockStand"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Layered_05.fbx", ("SM_Large_Rock_Layered_05",), "MeadowRockPillar"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Layered_04.fbx", ("SM_Large_Rock_Layered_04",), "MeadowRockCluster"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Layered_01.fbx", ("SM_Large_Rock_Layered_01",), "MeadowRockSlab"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Layered_08.fbx", ("SM_Large_Rock_Layered_08",), "MeadowRockShelf"),
    (models / "Rock_Part_01" / "SM_Large_Rock_Layered_09.fbx", ("SM_Large_Rock_Layered_09",), "MeadowRockMound"),
    (models / "SM_Grass_01.fbx", ("SM_Grass_01",), "GrassA"),
    (models / "SM_Grass_02.fbx", ("SM_Grass_02",), "GrassB"),
    (models / "SM_Grass_Shorts_001.fbx", ("SM_Grass_Shorts_001",), "GrassShort"),
    (models / "Bushe" / "SM_Fern_01.fbx", ("SM_Fern_01",), "Fern"),
    (models / "Bushe" / "SM_Bushe_01_LOD.fbx", ("Bushes_01_LOD1", "SM_Bushes_01_LOD1"), "Bush"),
    (models / "Bushe" / "SM_Raspberry_LOD.fbx", ("Raspberry_LOD1", "SM_Raspberry_LOD1"), "Raspberry"),
    (models / "Trunks" / "SM_Stump_01_LOD.fbx", ("SM_Stump_01_LOD1",), "Stump"),
    (models / "SM_Boletus_01.fbx", ("SM_Boletus_01",), "Mushroom"),
    (models / "Trees" / "Big Hight Spruce" / "SM_Hight_Spruce_LOD.fbx",
     ("Hight_Spruce_LOD1", "SM_Big_Hight_Spruce_LOD1"), "TallSpruce"),
    (models / "Trees" / "SM_Small_Spruce_02_LOD.fbx",
     ("Small_Spruce_02_LOD1", "SM_Small_Spruce_02_LOD1"), "YoungPine"),
    (models / "Trees" / "Birch" / "Birch_02" / "SM_Birch_02_LOD.fbx",
     ("Birch_02_LOD1", "SM_Birch_02_LOD1"), "SpreadingBirch"),
    (models / "Trees" / "Birch" / "Birch_03" / "SM_Birch_03_LOD.fbx",
     ("Birch_03_LOD1", "SM_Birch_03_LOD1"), "SlenderBirch"),
    (models / "Trees" / "Dried" / "SM_Dried_Wood_LOD.fbx", ("SM_Dried_Wood_LOD1",), "Snag"),
    (models / "Trees" / "Fallen" / "SM_Fallen_Tree_LOD.fbx", ("SM_Fallen_Tree_LOD1",), "Windfall"),
    (models / "Trunks" / "SM_Branchs_01_LOD.fbx", ("SM_Branch_01_LOD1",), "Branch"),
    # Collectible stick: thicker broken limb, distinct from the thin ground twigs.
    (models / "Trunks" / "SM_Branchs_02_LOD.fbx", ("SM_Branch_02_LOD0",), "Limb"),
    (models / "Bushe" / "SM_Fern_02.fbx", ("SM_Fern_02",), "BroadFern"),
    (models / "SM_Wild_Flower_01.fbx", ("SM_Wild_Flower_01",), "Wildflower"),
    (models / "SM_Wild_Flower_02.fbx", ("SM_Wild_Flower_02",), "WildflowerPink"),
    (models / "SM_Lavender.fbx", ("SM_Lavender",), "Lavender"),
    (models / "SM_Goldenrod.fbx", ("SM_Goldenrod",), "Goldenrod"),
    (models / "SM_Grass_With_Flowers.fbx", ("SM_Grass_With_Flowers",), "GrassFlowers"),
    (models / "SM_Sunflower_LOD.fbx", ("SM_Sunflower_LOD1",), "Sunflower"),
    (models / "SM_Reeds.fbx", ("SM_Reeds",), "Reeds"),
    (models / "SM_Lake_Reeds.fbx", ("SM_Lake_Reeds",), "LakeReeds"),
    (models / "SM_Reed_01.fbx", ("SM_Reed_01",), "ReedTall"),
    (models / "SM_Reed_03.fbx", ("SM_Reed_03",), "ReedTallB"),
    (models / "SM_Water_Lily_01.fbx", ("SM_Water_Lily_01",), "WaterLily"),
    (models / "SM_Water_Lily_02.fbx", ("SM_Water_Lily_02",), "WaterLilyPad"),
    (models / "SM_Water_Lily_03.fbx", ("SM_Water_Lily_03",), "WaterLilyBloom"),
    (models / "SM_Leaves_On_Water_01.fbx", ("SM_Leaves_On_Water_01 ",), "WaterLeaf"),
    (models / "SM_Leaves_On_Water_02.fbx", ("SM_Leaves_On_Water_02",), "WaterLeafB"),
    # Foliage cards only. The berry atlas would read as a second fruit bush.
    (models / "Bushe" / "SM_Junipper_LOD.fbx", ("Junipper_LOD1",), "Juniper"),
]

rock_maps = src / "Textures" / "Textures" / "Rock_Part_01" / "Classic_Version"
textures = {
    "Pine.png": src / "ForestTextures" / "Leaf_Textures" / "Pine.png",
    "Fir.png": src / "ForestTextures" / "Leaf_Textures" / "Fir.png",
    "Birch_green.png": src / "ForestTextures" / "Leaf_Textures" / "Birch_green.png",
    "Oak_green.png": src / "ForestTextures" / "Leaf_Textures" / "Oak_green.png",
    "Fern_1.png": src / "ForestTextures" / "Other_Flora_Textures" / "Fern_1.png",
    "Fern_2.png": src / "ForestTextures" / "Other_Flora_Textures" / "Fern_2.png",
    "Wild_Flower_01.png": src / "ForestTextures" / "Other_Flora_Textures" / "Wild_Flower_01.png",
    "Wild_Flower_02.png": src / "ForestTextures" / "Other_Flora_Textures" / "Wild_Flower_02.png",
    "Lavender.png": src / "ForestTextures" / "Other_Flora_Textures" / "Lavender.png",
    "Goldenrod.png": src / "ForestTextures" / "Other_Flora_Textures" / "goldenrod.png",
    "grass_with_flowers.png": src / "ForestTextures" / "Other_Flora_Textures" / "grass_with_flowers.png",
    "Reeds.png": src / "ForestTextures" / "Other_Flora_Textures" / "Reeds.png",
    "Lake_reeds.png": src / "ForestTextures" / "Other_Flora_Textures" / "Lake_reeds.png",
    "Water_leafs_Limnobium.png": src / "ForestTextures" / "Other_Flora_Textures" / "Water_leafs_Limnobium.png",
    "Water_leafs_Salvinia.png": src / "ForestTextures" / "Other_Flora_Textures" / "Water_leafs_Salvinia.png",
    "WaterNormal.png": src / "Textures" / "water-normal.png",
    "Bush_leafs_1.png": src / "ForestTextures" / "Other_Flora_Textures" / "Bush_leafs_1.png",
    "Juniper_Leafs.png": src / "ForestTextures" / "Bush_Textures" / "Juniper_Leafs.PNG",
    "Raspberry.png": src / "ForestTextures" / "Bush_Textures" / "Raspberry.PNG",
    "grass_short.png": src / "ForestTextures" / "Other_Flora_Textures" / "grass_short.png",
    "Tree_02.png": src / "ForestTextures" / "Tree_Texture" / "Tree_02.png",
    "Palette.png": src / "Textures" / "Polygon_Texture2.png",
    # Material assignments from the source .blend; each size has its own UV layout.
    "RockAtlas.png": rock_maps / "Small_Rocks_Texture_Atlas_1.png",
    "RockMedium.png": rock_maps / "Small_Rocks_Texture_Atlas_2.png",
    "RockLarge.png": rock_maps / "Small_Rocks_Texture_Atlas_18.png",
    "MeadowRockBoulder.png": rock_maps / "Small_Rocks_Texture_Atlas_17.png",
    "MeadowRockStand.png": rock_maps / "Small_Rocks_Texture_Atlas_14.png",
    "MeadowRockLayer.png": rock_maps / "Small_Rocks_Texture_Atlas_15.png",
    "Grass.png": src / "Textures" / "TerrainTextures" / "Grass.PNG",
}

remap = {
    "pine 4k.png": "Pine.png",
    "pine.png": "Pine.png",
    "fir.png": "Fir.png",
    "birch_green 4k.png": "Birch_green.png",
    "birch_green.png": "Birch_green.png",
    "birch_leavse_new": "Birch_green.png",
    "oak_green 4k.png": "Oak_green.png",
    "oak_green-4k 2.png": "Oak_green.png",
    "oak_green.png": "Oak_green.png",
    "fern_1.png": "Fern_1.png",
    "fern_2.png": "Fern_2.png",
    "wild_flower_01.png": "Wild_Flower_01.png",
    "bush_leafs_1.png": "Bush_leafs_1.png",
    "juniper.png": "Juniper_Leafs.png",
    "juniper_leafs.png": "Juniper_Leafs.png",
    "raspberry.png": "Raspberry.png",
    "grass_short.png": "grass_short.png",
    "tree_02.png": "Tree_02.png",
    "new palitra.jpg": "Palette.png",
    "polygon_texture2.png": "Palette.png",
}


def world_bounds(obj):
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    lo = Vector((min(v.x for v in corners), min(v.y for v in corners), min(v.z for v in corners)))
    hi = Vector((max(v.x for v in corners), max(v.y for v in corners), max(v.z for v in corners)))
    return lo, hi


bpy.ops.wm.read_factory_settings(use_empty=True)
exported = []
missing = []

for fbx, source_names, export_name in jobs:
    if not fbx.exists():
        missing.append(str(fbx))
        continue
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(fbx))
    imported = [obj for obj in bpy.data.objects if obj not in before]
    chosen = []
    for source_name in source_names:
        obj = next((item for item in imported if item.name == source_name and item.type == "MESH"), None)
        if obj is None:
            names = ", ".join(sorted(item.name for item in imported if item.type == "MESH"))
            missing.append(f"{fbx.name}:{source_name} [{names}]")
            chosen = []
            break
        chosen.append(obj)
    if not chosen:
        for obj in imported:
            bpy.data.objects.remove(obj, do_unlink=True)
        continue
    bpy.ops.object.select_all(action="DESELECT")
    for obj in chosen:
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.context.view_layer.objects.active = chosen[0]
    if len(chosen) > 1:
        bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    lo, hi = world_bounds(joined)
    # Standing trees already have their origin at the trunk's soil line. Centering
    # the asymmetric crown instead would put some birches metres off the collider.
    if "Trees" not in fbx.parts or export_name == "Windfall":
        joined.data.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)))
    joined.name = export_name
    joined.data.name = export_name
    joined.parent = None
    joined.matrix_world = Matrix.Identity(4)
    exported.append(joined)
    keep = set(exported)
    for obj in list(bpy.data.objects):
        if obj not in keep:
            bpy.data.objects.remove(obj, do_unlink=True)
    uv = joined.data.uv_layers.active
    uv_span = None
    if uv:
        us = [d.uv.x for d in uv.data]
        vs = [d.uv.y for d in uv.data]
        uv_span = (round(min(us), 3), round(max(us), 3), round(min(vs), 3), round(max(vs), 3))
    print(export_name, tuple(round(d, 3) for d in (hi - lo)), "uv", uv_span, "mats", [slot.material.name if slot.material else None for slot in joined.material_slots])

if missing:
    raise SystemExit("Nature export missing: " + "; ".join(missing))

out.mkdir(parents=True, exist_ok=True)
for name, path in textures.items():
    if not path.exists():
        raise SystemExit("Nature texture missing: " + str(path))
    shutil.copy2(path, out / name)

def bleed_rgb(rgb, alpha, cutoff):
    # Fill clipped and transparent texels from the nearest solid leaf or berry.
    # White atlas padding otherwise bleeds into the leaf edges in the mip chain.
    height, width = alpha.shape
    solid = alpha >= cutoff
    yy, xx = np.mgrid[0:height, 0:width]
    src_y = np.where(solid, yy, -1).astype(np.int32)
    src_x = np.where(solid, xx, -1).astype(np.int32)

    def shift(values, dy, dx):
        moved = np.full_like(values, -1)
        dst_y = slice(max(dy, 0), height + min(dy, 0))
        dst_x = slice(max(dx, 0), width + min(dx, 0))
        src_y0 = slice(max(-dy, 0), height + min(-dy, 0))
        src_x0 = slice(max(-dx, 0), width + min(-dx, 0))
        moved[dst_y, dst_x] = values[src_y0, src_x0]
        return moved

    step = 1
    while step * 2 < max(height, width):
        step *= 2
    offsets = ((-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1))
    while step >= 1:
        for oy, ox in offsets:
            near_y = shift(src_y, oy * step, ox * step)
            near_x = shift(src_x, oy * step, ox * step)
            have = src_y >= 0
            cand = near_y >= 0
            dist = np.where(have, (yy - src_y) ** 2 + (xx - src_x) ** 2, 1 << 30)
            offer = np.where(cand, (yy - near_y) ** 2 + (xx - near_x) ** 2, 1 << 30)
            better = cand & (offer < dist)
            src_y = np.where(better, near_y, src_y)
            src_x = np.where(better, near_x, src_x)
        step //= 2

    filled = src_y >= 0
    bled = rgb.copy()
    bled[filled] = rgb[src_y[filled], src_x[filled]]
    bled[solid] = rgb[solid]
    return bled


def shade_raspberry(path):
    # Pack leaves are lighter and yellower than the ferns around the clearing.
    image = bpy.data.images.load(str(path))
    image.colorspace_settings.name = "Non-Color"
    width, height = image.size
    pixels = np.array(image.pixels[:], dtype=np.float32).reshape(height, width, 4)
    rgb = pixels[:, :, :3]
    alpha = pixels[:, :, 3]
    leaf = (alpha > 0.08) & (rgb[:, :, 1] > rgb[:, :, 0] + 0.02) & (rgb[:, :, 1] > rgb[:, :, 2])
    scale = np.array([0.717, 0.750, 0.459], dtype=np.float32)
    rgb[leaf] = np.clip(rgb[leaf] * scale, 0, 1)
    pixels[:, :, :3] = bleed_rgb(rgb, alpha, 0.35)
    image.pixels = pixels.reshape(-1).tolist()
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    bpy.data.images.remove(image)

shade_raspberry(out / "Raspberry.png")

for image in bpy.data.images:
    key = Path(image.filepath.replace("\\", "/")).name.lower()
    mapped = remap.get(key)
    if mapped:
        image.filepath = str(out / mapped)
        image.reload()

bpy.ops.object.select_all(action="DESELECT")
for obj in exported:
    obj.select_set(True)
bpy.context.view_layer.objects.active = exported[0]
bpy.ops.export_scene.fbx(
    filepath=str(out / "Nature.fbx"),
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
fbm = out / "Nature.fbm" / "Raspberry.png"
if fbm.exists():
    shutil.copy2(out / "Raspberry.png", fbm)
print("exported", len(exported), "nature meshes")
