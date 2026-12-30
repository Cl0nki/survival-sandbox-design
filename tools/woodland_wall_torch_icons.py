"""Draw the wall torch for the inventory and the build menu."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

root = Path(__file__).resolve().parents[1] / "Game/Assets/Resources"
item_out = root / "WoodlandItems/WallTorch.png"
build_out = root / "WoodlandBuild/WallTorch.png"


def draw(path, shadow, grey):
    art = Image.new("RGBA", (400, 400))
    brush = ImageDraw.Draw(art)
    wood = ("6a7178", "8b9299", "b7bdc2") if grey else ("5a3a22", "8a5a32", "c49258")
    iron = ("5c636a", "7a8288") if grey else ("3d2a1c", "6b4328")

    def poly(color, *points):
        brush.polygon([(4 * x, 4 * y) for x, y in points], "#" + color)

    def line(color, width, *points):
        brush.line([(4 * x, 4 * y) for x, y in points], "#" + color, round(4 * width), joint="curve")

    # Wall plate and bracket, with the torch seated in the cup.
    poly(wood[0], (16, 30), (40, 24), (44, 82), (18, 88))
    poly(wood[1], (20, 34), (37, 30), (40, 78), (23, 82))
    poly(wood[2], (23, 36), (31, 34), (32, 50), (24, 52))
    line(iron[0], 6, (38, 58), (56, 54))
    line(wood[1], 3.2, (38, 57), (55, 53))
    poly(iron[0], (50, 46), (70, 42), (74, 60), (52, 64))
    poly(iron[1], (54, 49), (67, 46), (70, 57), (55, 60))
    line(wood[0], 10, (58, 86), (66, 48))
    line(wood[1], 6.5, (58, 85), (65, 49))
    line(wood[2], 2.2, (56, 78), (63, 52))
    line(iron[0], 8, (63, 52), (68, 38))
    if grey:
        for r, c in ((17, "d2d3cc"), (10, "fff6df"), (4, "ffffff")):
            brush.ellipse(((70 - r) * 4, (24 - r) * 4, (70 + r) * 4, (24 + r) * 4), "#" + c)
    else:
        for r, c in ((17, "c45a18"), (11, "ef8a2a"), (6, "ffd27a"), (3, "fff3c4")):
            brush.ellipse(((70 - r) * 4, (24 - r) * 4, (70 + r) * 4, (24 + r) * 4), "#" + c)
    if shadow:
        shade = Image.new("RGBA", art.size)
        shade.paste((0, 0, 0, 185), (0, 11, 400, 411), art.getchannel("A").filter(ImageFilter.GaussianBlur(9)))
        art = Image.alpha_composite(shade, art)
    art.resize((128, 128), Image.Resampling.LANCZOS).save(path)


if __name__ == "__main__":
    item_out.parent.mkdir(exist_ok=True)
    build_out.parent.mkdir(exist_ok=True)
    draw(item_out, shadow=False, grey=False)
    draw(build_out, shadow=True, grey=True)
    print(item_out)
    print(build_out)
