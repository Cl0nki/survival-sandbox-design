"""Render the raised garden bed for the build menu and the inventory."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

root = Path(__file__).resolve().parents[1] / "Game/Assets/Resources"
build_out = root / "WoodlandBuild/Planter.png"
item_out = root / "WoodlandItems/Planter.png"

# Same boxes as WoodlandCampArt's planter: center, size, role.
# Boards stop at the corner posts so every outer corner is a closed square.
BOXES = [
    ((0, .11, 0), (1.46, .20, .86), "soil"),
    ((0, .09, .54), (1.56, .16, .12), "wood"),
    ((0, .09, -.54), (1.56, .16, .12), "wood"),
    ((0, .25, .54), (1.56, .12, .12), "wood"),
    ((0, .25, -.54), (1.56, .12, .12), "wood"),
    ((.82, .09, 0), (.12, .16, .96), "wood"),
    ((-.82, .09, 0), (.12, .16, .96), "wood"),
    ((.82, .25, 0), (.12, .12, .96), "wood"),
    ((-.82, .25, 0), (.12, .12, .96), "wood"),
    ((.82, .17, .52), (.16, .34, .16), "post"),
    ((.82, .17, -.52), (.16, .34, .16), "post"),
    ((-.82, .17, .52), (.16, .34, .16), "post"),
    ((-.82, .17, -.52), (.16, .34, .16), "post"),
    ((0, .22, 0), (1.44, .04, .84), "soil"),
    ((-.45, .245, 0), (.08, .016, .76), "furrow"),
    ((-.15, .245, 0), (.08, .016, .76), "furrow"),
    ((.15, .245, 0), (.08, .016, .76), "furrow"),
    ((.45, .245, 0), (.08, .016, .76), "furrow"),
]

BUILD = {
    "wood": {"yp": (248, 248, 242), "xp": (214, 218, 222), "zp": (176, 182, 188), "in": (156, 162, 168)},
    "post": {"yp": (230, 232, 226), "xp": (188, 194, 200), "zp": (150, 156, 164), "in": (140, 146, 152)},
    "soil": {"yp": (176, 180, 184), "xp": (142, 146, 152), "zp": (118, 122, 128), "in": (118, 122, 128)},
    "furrow": {"yp": (132, 136, 142), "xp": (112, 116, 122), "zp": (96, 100, 106), "in": (96, 100, 106)},
}
ITEM = {
    "wood": {"yp": (214, 154, 92), "xp": (176, 112, 62), "zp": (132, 78, 42), "in": (112, 68, 38)},
    "post": {"yp": (168, 112, 64), "xp": (122, 76, 42), "zp": (92, 56, 32), "in": (84, 50, 28)},
    "soil": {"yp": (122, 82, 52), "xp": (92, 60, 38), "zp": (72, 46, 30), "in": (72, 46, 30)},
    "furrow": {"yp": (86, 56, 36), "xp": (68, 44, 28), "zp": (54, 34, 22), "in": (54, 34, 22)},
}


def project(x, y, z, scale, ox, oy):
    # Mirrored so the long side runs the same way as the crate and workbench.
    return ox + (z - x) * scale, oy + (x + z) * scale * 0.52 - y * scale


def faces_of(center, size):
    cx, cy, cz = center
    hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
    return {
        "xn": [(cx - hx, cy - hy, cz - hz), (cx - hx, cy - hy, cz + hz), (cx - hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz - hz)],
        "xp": [(cx + hx, cy - hy, cz - hz), (cx + hx, cy - hy, cz + hz), (cx + hx, cy + hy, cz + hz), (cx + hx, cy + hy, cz - hz)],
        "zn": [(cx - hx, cy - hy, cz - hz), (cx + hx, cy - hy, cz - hz), (cx + hx, cy + hy, cz - hz), (cx - hx, cy + hy, cz - hz)],
        "zp": [(cx - hx, cy - hy, cz + hz), (cx + hx, cy - hy, cz + hz), (cx + hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz + hz)],
        "yp": [(cx - hx, cy + hy, cz - hz), (cx + hx, cy + hy, cz - hz), (cx + hx, cy + hy, cz + hz), (cx - hx, cy + hy, cz + hz)],
    }


def span(scale):
    xs, ys = [], []
    for center, size, _role in BOXES:
        cx, cy, cz = center
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        for x in (cx - hx, cx + hx):
            for y in (cy - hy, cy + hy):
                for z in (cz - hz, cz + hz):
                    px, py = project(x, y, z, scale, 0, 0)
                    xs.append(px)
                    ys.append(py)
    return min(xs), min(ys), max(xs), max(ys)


def render(path, palette, shadow):
    art = Image.new("RGBA", (400, 400))
    draw = ImageDraw.Draw(art)
    pad = 28 if shadow else 22
    left, top, right, bottom = span(1)
    scale = min((400 - 2 * pad) / (right - left), (400 - 2 * pad) / (bottom - top))
    left, top, right, bottom = span(scale)
    ox = (400 - (right - left)) / 2 - left
    oy = (400 - (bottom - top)) / 2 - top - (6 if shadow else 0)
    def emit(center, size, role, keys):
        faces = faces_of(center, size)
        for key, shade in keys:
            pts = [project(x, y, z, scale, ox, oy) for x, y, z in faces[key]]
            draw.polygon(pts, fill=palette[role][shade] + (255,))

    # Long boards defeat a centroid sort, so walls are drawn back to front and posts last.
    soil = [box for box in BOXES if box[2] in ("soil", "furrow")]
    walls = [box for box in BOXES if box[2] == "wood"]
    posts = [box for box in BOXES if box[2] == "post"]
    for center, size, role in soil:
        emit(center, size, role, (("xn", "xp"), ("zp", "zp"), ("yp", "yp")))
    far = [box for box in walls if box[0][2] < 0 or box[0][0] > 0]
    near_walls = [box for box in walls if box not in far]
    for center, size, role in far + near_walls:
        # The camera-facing board keeps the same light top as the far rim.
        emit(center, size, role, (("xn", "xp"), ("zp", "zp"), ("yp", "yp")))
    for center, size, role in sorted(posts, key=lambda box: -box[0][0] + box[0][2]):
        emit(center, size, role, (("xn", "xp"), ("zp", "zp"), ("yp", "yp")))
    if shadow:
        shade_img = Image.new("RGBA", (400, 400))
        shade_img.putalpha(art.getchannel("A").filter(ImageFilter.GaussianBlur(8)).point(lambda v: v * 0.8))
        out = Image.new("RGBA", (400, 400))
        out.alpha_composite(shade_img, (0, 9))
        out.alpha_composite(art)
        art = out
    art.resize((128, 128), Image.Resampling.LANCZOS).save(path)


if __name__ == "__main__":
    render(build_out, BUILD, shadow=True)
    render(item_out, ITEM, shadow=False)
    print(build_out)
    print(item_out)
