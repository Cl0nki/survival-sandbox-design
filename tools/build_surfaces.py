"""Build wood and stone building surfaces with grain, facets and normals."""
from math import sin
from pathlib import Path

from PIL import Image, ImageFilter


root = Path(__file__).resolve().parents[1]
wood_src = root / "assets" / "extracted" / "FantasyStone" / "POLY-Tower" / "T_Floor_A_1.png"
wall_src = root / "assets" / "extracted" / "FantasyStone" / "POLY-Tower" / "T_OLWall_A.png"
rock_src = root / "assets" / "extracted" / "FantasyStone" / "POLY-Fantasy_House__Builder" / "T_Rock_Wall_A.png"
out = root / "Game" / "Assets" / "Resources" / "Animpic" / "Survival"
preview = root / "Game" / "Logs" / "build-surfaces"
ATLAS = 1024
COLS = ROWS = 8
TILE_W, TILE_H, PAD = 118, 110, 8


def luma(rgb):
    r, g, b = rgb
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def clamp(value, lo=0.0, hi=1.0):
    return lo if value < lo else hi if value > hi else value


def sample(pixels, size, u, v):
    x = u * (size - 1)
    y = v * (size - 1)
    x0, y0 = int(x) % size, int(y) % size
    x1, y1 = (x0 + 1) % size, (y0 + 1) % size
    tx, ty = x - int(x), y - int(y)

    def pix(px, py):
        return pixels[py * size + px]

    a, b = pix(x0, y0), pix(x1, y0)
    c, d = pix(x0, y1), pix(x1, y1)
    top = tuple(a[i] + (b[i] - a[i]) * tx for i in range(3))
    bot = tuple(c[i] + (d[i] - c[i]) * tx for i in range(3))
    return tuple(top[i] + (bot[i] - top[i]) * ty for i in range(3))


def load_rgb(path, size):
    image = Image.open(path).convert("RGB").resize((size, size), Image.Resampling.LANCZOS)
    return list(image.getdata()), size


def height_to_normal(height, width, height_px, strength, wrap=True):
    normals = Image.new("RGB", (width, height_px))
    put = normals.load()
    for y in range(height_px):
        if wrap:
            ym, yp = (y - 1) % height_px, (y + 1) % height_px
        else:
            ym, yp = max(0, y - 1), min(height_px - 1, y + 1)
        for x in range(width):
            if wrap:
                xm, xp = (x - 1) % width, (x + 1) % width
            else:
                xm, xp = max(0, x - 1), min(width - 1, x + 1)
            dx = (height[y * width + xp] - height[y * width + xm]) * strength
            dy = (height[yp * width + x] - height[ym * width + x]) * strength
            nx, ny, nz = -dx, -dy, 1.0
            length = (nx * nx + ny * ny + nz * nz) ** 0.5
            put[x, y] = (
                int(clamp(nx / length * 0.5 + 0.5) * 255),
                int(clamp(ny / length * 0.5 + 0.5) * 255),
                int(clamp(nz / length * 0.5 + 0.5) * 255),
            )
    return normals


def blur_luma(values, size, radius):
    image = Image.new("L", (size, size))
    image.putdata([int(clamp(v / 255) * 255) for v in values])
    return list(image.filter(ImageFilter.GaussianBlur(radius=radius)).getdata())


def write_wood():
    wall = Image.open(wall_src).convert("RGB")
    # Clean board interior from the local wall pack; grain stays horizontal.
    face = wall.crop((920, 1994, 1680, 2118)).resize((1024, 1024), Image.Resampling.LANCZOS)
    face_px = list(face.getdata())
    raw = [luma(face_px[i]) for i in range(1024 * 1024)]
    low = blur_luma(raw, 1024, 14)
    mid = blur_luma(raw, 1024, 3)
    mean = sum(raw) / len(raw)
    albedo = Image.new("RGB", (1024, 1024))
    put = albedo.load()
    height = [0.0] * (1024 * 1024)
    for y in range(1024):
        band = 0.040 * sin(y * 0.033 + 0.4) + 0.018 * sin(y * 0.087 + 1.9)
        for x in range(1024):
            i = y * 1024 + x
            detail = (raw[i] - low[i]) / 255
            ridge = (mid[i] - low[i]) / 255
            tone = (raw[i] - mean) / 255
            wobble = 0.55 * sin(x * 0.013 + y * 0.004) + 0.25 * sin(x * 0.031 - 0.7)
            fiber = 0.038 * sin(y * 0.15 + wobble)
            fiber += 0.020 * sin(y * 0.31 - x * 0.009 + 1.2)
            fiber += 0.012 * sin(y * 0.54 + x * 0.006)
            shade = clamp(0.88 + tone * 2.4 + detail * 6.8 + ridge * 3.4 + fiber + band, 0.58, 1.0)
            put[x, y] = (int(shade * 255), int(shade * 246), int(shade * 228))
            height[i] = clamp(0.50 + tone * 1.6 + detail * 5.8 + ridge * 2.8 + fiber * 1.8 + band * 0.9)
    albedo, height = tile_blend(albedo, height, 1024, 48)
    normal = height_to_normal(height, 1024, 1024, 8.2)
    return albedo, normal


def tile_blend(albedo, height, size, margin):
    pixels = albedo.load()
    for y in range(size):
        for x in range(size):
            wx = min(x, size - 1 - x) / margin
            wy = min(y, size - 1 - y) / margin
            w = clamp(min(wx, wy))
            if w >= 1:
                continue
            ox, oy = (x + size // 2) % size, (y + size // 2) % size
            a, b = pixels[x, y], pixels[ox, oy]
            mix = 0.5 * (1 - w)
            pixels[x, y] = tuple(int(a[i] * (1 - mix) + b[i] * mix) for i in range(3))
            i, j = y * size + x, oy * size + ox
            height[i] = height[i] * (1 - mix) + height[j] * mix
    return albedo, height


def orient(x, y, width, height, turn, mirror):
    if mirror:
        x = width - 1 - x
    if turn:
        return width - 1 - x, height - 1 - y
    return x, y


def write_stone():
    rock, size = load_rgb(rock_src, 1536)
    mean = sum(luma(px) for px in rock) / (size * size * 255)
    # Mortar lives in the atlas padding so joints stay a quiet stone gray.
    atlas = Image.new("RGB", (ATLAS, ATLAS), (86, 88, 90))
    height_img = [0.30] * (ATLAS * ATLAS)
    put = atlas.load()
    for row in range(ROWS):
        for col in range(COLS):
            index = row * COLS + col
            x0 = PAD + col * (TILE_W + PAD)
            y0 = PAD + row * (TILE_H + PAD)
            ox = (index * 173 + 40) % (size - TILE_W - 1)
            oy = (index * 131 + 70) % (size - TILE_H - 1)
            turn = index % 2
            mirror = (index // 2) % 2
            base = 0.348 + 0.014 * (index % 6)
            if index % 11 == 2:
                base = 0.430
            for y in range(TILE_H):
                for x in range(TILE_W):
                    sx, sy = orient(x, y, TILE_W, TILE_H, turn, mirror)
                    rgb = rock[((oy + sy) % size) * size + ((ox + sx) % size)]
                    n = luma(rgb) / 255
                    rgb2 = sample(rock, size, ((ox + sx) * 0.52 + 90) / size, ((oy + sy) * 0.52 + 40) / size)
                    n2 = luma(rgb2) / 255
                    facet = (n - mean) * 1.28 + (n2 - mean) * 0.22
                    shade = clamp(base + facet, 0.18, 0.62)
                    edge = min(x, y, TILE_W - 1 - x, TILE_H - 1 - y)
                    bevel = 0.0
                    if edge < 7:
                        t = edge / 7
                        # Light from the top-left so each block reads as a raised face.
                        light = 0.10 * (1 - t) * ((1 if x < TILE_W * 0.5 else -0.35) + (1 if y > TILE_H * 0.5 else -0.42))
                        shade = clamp(shade * (0.74 + 0.26 * t) + light, 0.18, 0.66)
                        bevel = (1 - t) * 0.42
                    if index % 5 == 1 and x < 12 and y > TILE_H - 14:
                        shade *= 0.84
                    if index % 7 == 3 and x > TILE_W - 11 and y < 10:
                        shade *= 0.86
                    put[x0 + x, y0 + y] = (
                        int(clamp(shade * 0.96) * 255),
                        int(clamp(shade * 0.985) * 255),
                        int(clamp(min(0.60, shade * 1.04)) * 255),
                    )
                    # Slight crown so the block face sits above the mortar.
                    crown = 0.06 * (1 - ((x / TILE_W) - 0.5) ** 2 * 1.4) * (1 - ((y / TILE_H) - 0.5) ** 2 * 1.4)
                    height_img[(y0 + y) * ATLAS + (x0 + x)] = clamp(0.46 + facet * 1.15 + crown - bevel)
    normal = height_to_normal(height_img, ATLAS, ATLAS, 6.8, wrap=False)
    return atlas, normal


def save_pair(albedo, normal, albedo_name, normal_name):
    out.mkdir(parents=True, exist_ok=True)
    preview.mkdir(parents=True, exist_ok=True)
    albedo.save(out / albedo_name)
    normal.save(out / normal_name)
    albedo.save(preview / albedo_name)
    normal.save(preview / normal_name)
    print("wrote", out / albedo_name, out / normal_name)


if not wood_src.exists() or not wall_src.exists() or not rock_src.exists():
    raise SystemExit("Missing local wood or stone source textures.")
save_pair(*write_wood(), "Wood.png", "WoodN.png")
save_pair(*write_stone(), "Stone.png", "StoneN.png")
print("built wood and stone surfaces")
