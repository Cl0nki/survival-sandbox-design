"""Bake the build hotbar from the project's Buildable renders and drawn details (Pillow)."""
import re
import runpy
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageOps

game = Path(__file__).resolve().parents[1] / "Game"
output = game / "Assets/Resources/WoodlandBuild"
output.mkdir(exist_ok=True)
renders = game / "Builds/Buildable/thumbs"
catalog = (game / "Assets/Woodland/Core/WoodlandBuildCatalog.cs").read_text(encoding="utf-8")
pieces = dict(re.findall(r'new\(SiteKind\.(\w+),"[^"]*","[^"]*","([^"]*)"', catalog.split("BuildPiece[] Props")[0]))
dark, shade, mid, light, glint = "#424754", "#666e7b", "#a4abb2", "#d2d3cc", "#fff6df"


def canvas():
    return Image.new("RGBA", (400, 400))


def face(color, *points):
    ImageDraw.Draw(art).polygon([(x*4, y*4) for x, y in points], color)


def line(color, size, *points):
    ImageDraw.Draw(art).line([(x*4, y*4) for x, y in points], color, size*4, joint="curve")


def render(mesh, width=90, height=90, x=50, y=50):
    with Image.open(renders / (mesh+".png")) as source:
        img = source.crop(source.getbbox())
    alpha = img.getchannel("A")
    gray = ImageOps.autocontrast(img.convert("L"), cutoff=(1, 1), mask=alpha)
    # Lift the shadows on dark timber while retaining the facets and nail heads.
    gray = gray.point([round(255*(i/255)**.68) for i in range(256)])
    img = ImageOps.colorize(gray, dark, glint, "#b1b5bb").convert("RGBA")
    img.putalpha(alpha)
    img = ImageOps.contain(img, (width*4, height*4), Image.Resampling.LANCZOS)
    art.alpha_composite(img, (x*4-img.width//2, y*4-img.height//2))


def save(name, size=128, scale=1):
    shadow = canvas()
    shadow.putalpha(art.getchannel("A").filter(ImageFilter.GaussianBlur(8)).point(lambda v: v*.8))
    result = canvas()
    result.alpha_composite(shadow, (0, 9))
    result.alpha_composite(art)
    if scale != 1:
        # Scale around the hotspot without changing the native cursor texture size.
        side = round(result.width / scale)
        offset = round((side - result.width) / size)
        padded = Image.new("RGBA", (side, side))
        padded.alpha_composite(result, (offset, offset))
        result = padded
    result.resize((size, size), Image.Resampling.LANCZOS).save(output / (name+".png"))


for name, mesh in pieces.items():
    if name == "Flag" or not mesh:
        continue
    art = canvas()
    render(mesh)
    save(name)

art = canvas()
render(pieces["Floor"], 90, 52, 50, 69)
line(dark, 6, (39, 70), (39, 6))
line(light, 3, (38, 69), (38, 5))
face(shade, (41, 9), (80, 17), (69, 29), (82, 42), (41, 35))
face(light, (41, 9), (56, 8), (64, 14), (59, 38), (41, 35))
face(mid, (56, 8), (80, 17), (59, 38))
line(glint, 2, (42, 10), (56, 9), (75, 16))
save("Flag")

art = canvas()
face(mid, (13, 47), (40, 15), (67, 46), (67, 92), (13, 81))
face(shade, (67, 46), (91, 36), (91, 78), (67, 92))
for y in range(49, 81, 9):
    line(shade, 1, (13, y), (67, y+11))
    line(dark, 1, (68, y+11), (90, y-2))
face(dark, (29, 84), (29, 52), (50, 56), (50, 89))
line(light, 3, (27, 83), (27, 50), (51, 54), (51, 89))
face(dark, (4, 46), (39, 8), (96, 37), (66, 59), (39, 24), (10, 51))
face(light, (39, 8), (67, 5), (96, 37), (66, 52))
face(mid, (47, 18), (75, 14), (96, 37), (66, 52))
line(glint, 4, (6, 45), (39, 10), (66, 52))
save("House")


def step(x, y, w, dx, dy):
    face(shade, (x, y), (x+w, y+10), (x+w, y+18), (x, y+8))
    face(dark, (x+w, y+10), (x+w+dx, y+10-dy), (x+w+dx, y+20-dy), (x+w, y+18))
    face(light, (x, y), (x+dx, y-dy), (x+w+dx, y+10-dy), (x+w, y+10))
    line(glint, 2, (x, y), (x+w, y+10))


for name in ("StraightStair", "TurnStair", "OuterStair"):
    art = canvas()
    turn = name == "TurnStair"
    if turn:
        for i in range(3):
            step(35-10*i, 16+11*i, 33, 11, 6)
        step(15, 48, 57, 15, 9)
    for i in range(3 if turn else 6):
        step(46-8*i, 77-12*i, 39, 9, 5)
    if name == "OuterStair":
        for i in (0, 20, 40):
            line(mid, 5, (46-i, 76-1.5*i), (46-i, 55-1.5*i))
        line(shade, 6, (5, 2), (50, 58))
        line(glint, 2, (5, 1), (50, 57))
    save(name)

art = canvas()
render(pieces["BonfireA"], 90, 50, 50, 69)
face(shade, (47, 68), (26, 55), (20, 30), (35, 38), (49, 4), (75, 36), (76, 53), (58, 68))
face(light, (47, 68), (30, 46), (41, 45), (49, 4), (63, 31), (60, 48), (76, 37), (65, 59))
face(glint, (47, 68), (39, 53), (49, 32), (59, 56))
save("Fire")


def frame(left, top, right, bottom):
    path = [(left, bottom), (left, top), (right, top), (right, bottom)]
    line(dark, 12, *path)
    line(mid, 8, *path)
    line(light, 3, *path)


for name in ("CutDoor", "CutWindow", "FitDoor", "FitGlass", "FitBars", "RemoveInsert", "Repair", "Openings"):
    art = canvas()
    if name == "CutWindow":
        render("SM_Window_Lvl_1")
    elif name == "FitDoor":
        render("SM_Door_With_Step")
    elif name in ("CutDoor", "Openings"):
        frame(21, 11, 77, 92)
        if name == "Openings":
            face(light, (22, 14), (58, 24), (58, 96), (22, 88))
            for x in (30, 40, 50):
                line(mid, 2, (x, 17), (x, 90))
            line(dark, 6, (45, 57), (52, 57))
        else:
            for y in range(17, 87, 14):
                line(glint, 3, (31, y), (31, y+8))
                line(glint, 3, (67, y), (67, y+8))
    elif name in ("FitGlass", "FitBars"):
        if name == "FitGlass":
            face("#a3b9c3", (14, 16), (86, 16), (86, 84), (14, 84))
            face("#80939f", (14, 84), (86, 16), (86, 84))
            line(glint, 6, (23, 49), (47, 25))
            line(light, 3, (27, 62), (63, 26))
        else:
            for x in range(27, 85, 15):
                line(shade, 8, (x, 16), (x, 84))
                line(light, 3, (x-2, 16), (x-2, 84))
            line(mid, 6, (15, 51), (85, 51))
        frame(12, 14, 88, 86)
        line(mid, 9, (7, 86), (93, 86))
    else:
        render("SM_Window_Lvl_1" if name == "RemoveInsert" else pieces["Wall"], 75, 87, 40, 49)
        if name == "RemoveInsert":
            line(dark, 15, (38, 54), (90, 54))
            line(light, 10, (37, 53), (82, 53))
            face(glint, (69, 32), (97, 53), (69, 74))
        else:
            line(dark, 14, (41, 91), (80, 40))
            line(mid, 9, (39, 90), (78, 39))
            line(light, 17, (56, 28), (92, 55))
            line(glint, 4, (59, 21), (96, 49))
    save(name)

# Planter is rendered from the same boxes as the in-world bed.
runpy.run_path(str(Path(__file__).with_name("woodland_planter_icons.py")))

art = canvas()
face(shade, (8, 78), (18, 18), (28, 22), (26, 82))
face(mid, (26, 82), (28, 22), (40, 16), (42, 78))
face(light, (42, 78), (40, 16), (54, 20), (52, 84))
face(shade, (52, 84), (54, 20), (68, 14), (70, 80))
face(mid, (70, 80), (68, 14), (82, 18), (80, 86))
face(dark, (18, 48), (84, 40), (90, 52), (22, 62))
face(light, (18, 48), (84, 40), (86, 46), (20, 54))
line(shade, 4, (22, 62), (22, 88))
line(shade, 4, (86, 52), (86, 82))
save("Walkway")

art = canvas()
line(shade, 7, (34, 8), (34, 92))
line(mid, 5, (36, 8), (36, 92))
line(shade, 7, (66, 8), (66, 92))
line(mid, 5, (64, 8), (64, 92))
for y in range(18, 88, 12):
    line(light, 4, (34, y), (66, y))
save("Ladder")

art = canvas()
face(shade, (6, 43), (46, 9), (46, 30), (77, 30), (92, 46), (92, 86), (72, 86),
     (72, 57), (46, 57), (46, 78))
face(light, (6, 43), (46, 9), (46, 30), (77, 30), (92, 46), (92, 79), (77, 79),
     (77, 52), (46, 52), (46, 71))
save("Back")

art = canvas()
render(pieces["Wall"], 78, 86, 46, 50)
line(dark, 16, (22, 22), (78, 78))
line("#c43b32", 11, (24, 22), (78, 76))
line(dark, 16, (78, 22), (22, 78))
line("#c43b32", 11, (76, 22), (22, 76))
save("Demolish")

# Native pointer: keep the tip at pixel (1, 1) and the silhouette clear over terrain.
art = canvas()
face(dark, (3, 3), (84, 49), (54, 53), (73, 81), (53, 94), (34, 65), (12, 86))
face(shade, (8, 10), (74, 47), (47, 50), (68, 80), (54, 89), (35, 59), (15, 78))
face(light, (8, 10), (40, 51), (15, 73))
face(mid, (8, 10), (74, 47), (40, 51))
face(glint, (8, 10), (19, 69), (15, 73))
face(glint, (8, 10), (74, 47), (60, 45))
face(mid, (35, 56), (43, 50), (64, 80), (55, 85))
face(light, (35, 56), (39, 53), (59, 83), (55, 85))
save("Cursor", 32, scale=0.6)
