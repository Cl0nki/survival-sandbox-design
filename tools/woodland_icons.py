"""Draw original transparent woodland inventory art. Run with Python + Pillow."""
from pathlib import Path
import sys
from random import Random
from PIL import Image, ImageDraw, ImageFilter

output = Path(__file__).resolve().parents[1] / "Game/Assets/Resources/WoodlandItems"
output.mkdir(exist_ok=True)
rng = Random(13)


def poly(color, *points):
    brush.polygon([(4*x, 4*y) for x, y in points], "#" + color)


def line(color, width, *points):
    brush.line([(4*x, 4*y) for x, y in points], "#" + color, round(4*width), joint="curve")


def rock(x, y, s, dark=False, pebble=False):
    def face(c, *pts):
        poly(c, *((x+i*s, y+j*s) for i, j in pts))
    a, b, c, d, e, f = (["3a3a3a","4e4e4e","5d5d5d","6a6a6a","7a7a7a","454545"] if pebble else
                        ["484343","756962","958878","b9a68b","d8c5a6","655a52"] if dark else
                        ["4a4d56","73777a","939596","b4b2aa","dbd6c8","646973"])
    face(a,(0,33),(12,11),(39,0),(64,6),(77,26),(67,46),(25,52),(4,43))
    face(b,(0,33),(12,11),(36,21),(25,48))
    face(d,(12,11),(39,0),(64,6),(48,18),(36,21))
    face(e,(12,11),(39,0),(26,10),(36,21))
    face(c,(36,21),(48,18),(64,6),(56,34),(25,48))
    face(b,(64,6),(77,26),(56,34))
    face(f,(56,34),(77,26),(67,46),(25,48))
    face(d,(4,30),(12,11),(17,14))
    face(e,(36,21),(48,18),(62,8),(49,20))
    face(f,(0,33),(8,36),(25,48),(4,43))
    face(a,(46,38),(51,29),(49,37),(55,43))
    face(d,(32,32),(36,21),(39,24))


def stick(x, y, u, v, w, dark=False):
    bark, body, mid, light, grain, cut = (
        ("2c241e","5a4a3c","6e5c4c","8a7662","3e342c",("3a3028","8a7662","6a5848"))
        if dark else
        ("40281e","835032","b67a46","dba366","62402b",("58351f","efbd7e","ba794b"))
    )
    line(bark,w+2,(x,y),(u,v))
    line(body,w,(x,y-1),(u,v-1))
    line(mid,w*.52,(x-1,y-w*.21),(u-1,v-w*.21))
    line(light,w*.17,(x-2,y-w*.34),(u-1,v-w*.38))
    for i in range(6):
        t = rng.random()*.8
        p, q = x+(u-x)*t, y+(v-y)*t
        line(grain,1.3,(p,q),(p+6,q-3))
    for r, c in zip((w*.52,w*.39,w*.21), cut):
        brush.ellipse(((x-r)*4,(y-r)*4,(x+r)*4,(y+r)*4),"#"+c)


ICONS = ("Pebble","Branch","Fibre","Berries","Wood","Stone","Axe","Pick","StoneTool","Handle","Torch","CookedBerries","Bandage","Meat","CookedMeat","Bow","Spear","Arrow","Pistol","Bullet","Mushrooms","CookedMushrooms","Rifle","RifleRound","ArmyPistol","CivilianPistol","PolicePistol","Revolver","ArmyShotgun","PoliceShotgun","PumpShotgun","AssaultShotgun","ArmySmg","CivilianSmg","PoliceSmg","SpecialSmg","TacticalSmg","Rifle545","Rifle556","Rifle556Proto","Rifle939","Bullpup","ArmySniper","PoliceSniper","PrecisionSniper","HeavySniper","Lmg","Hmg","RocketLauncher","RocketLauncherB","CombatAxe","CombatKnife","FlickKnife","Karambit","Kukri","Machete","ThrowingKnife","Bayonet545","Bayonet556","SapperShovel","SapperShovelB","FragGrenade","SmokeGrenade","StunGrenade","Molotov","C4","AntiTankMine","InfantryMine","Rocket","Ammo380","Ammo357","Ammo45","Ammo57","Ammo545","Ammo556","Ammo762","Ammo939","Ammo300","Ammo50","Buckshot","Slug","Charcoal","Laser")

MESH_ICONS = {
    "Pistol","Bullet","Rifle","RifleRound","ArmyPistol","CivilianPistol","PolicePistol","Revolver",
    "ArmyShotgun","PoliceShotgun","PumpShotgun","AssaultShotgun","ArmySmg","CivilianSmg","PoliceSmg",
    "SpecialSmg","TacticalSmg","Rifle545","Rifle556","Rifle556Proto","Rifle939","Bullpup","ArmySniper",
    "PoliceSniper","PrecisionSniper","HeavySniper","Lmg","Hmg","RocketLauncher","RocketLauncherB",
    "CombatAxe","CombatKnife","FlickKnife","Karambit","Kukri","Machete","ThrowingKnife","Bayonet545",
    "Bayonet556","SapperShovel","SapperShovelB","FragGrenade","SmokeGrenade","StunGrenade","Molotov",
    "C4","AntiTankMine","InfantryMine","Rocket","Ammo380","Ammo357","Ammo45","Ammo57","Ammo545",
    "Ammo556","Ammo762","Ammo939","Ammo300","Ammo50","Buckshot","Slug","MagPistol","MagRifle",
    "MagArmyPistol","MagCivilianPistol","MagPolicePistol","MagAssaultShotgun","MagArmySmg","MagPoliceSmg",
    "MagSpecialSmg","MagTacticalSmg","MagRifle545","MagRifle556","MagRifle939","MagBullpup",
    "MagArmySniper","MagPoliceSniper","MagPrecisionSniper","MagHeavySniper",
}

for name in ICONS:
    if len(sys.argv) > 1 and name not in sys.argv[1:]:
        continue
    if name in MESH_ICONS:
        continue
    art = Image.new("RGBA",(400,400))
    brush = ImageDraw.Draw(art)
    if name == "Pebble":
        rock(8,22,1.03,pebble=True)
        rock(55,57,.43,pebble=True)
    elif name == "Stone":
        rock(19,15,.87,True)
        rock(6,44,.7,True)
        rock(47,51,.53,True)
    elif name == "StoneTool":
        poly("393d44",(14,76),(23,49),(50,26),(85,12),(76,54),(51,84),(25,88))
        poly("d5d4cc",(14,76),(23,49),(50,26),(85,12),(54,41),(33,51))
        poly("a4a8aa",(14,76),(33,51),(54,41),(85,12),(62,56),(38,74))
        poly("565b61",(14,76),(38,74),(62,56),(76,54),(51,83),(25,87))
        poly("777e84",(62,56),(85,12),(76,54))
        poly("7b8188",(33,51),(54,41),(39,63))
        poly("e4e2d9",(23,49),(50,26),(40,39))
        for i in range(3):
            line("553822",5,(18+i*6,63-i*5),(39+i*6,84-i*5))
            line("c59558",3,(18+i*6,62-i*5),(39+i*6,83-i*5))
    elif name == "Handle":
        stick(16,82,82,16,14)
        line("e7bd82",3,(31,63),(77,17))
        for i in range(4):
            line("56341d",4,(16+i*4,70-i*4),(29+i*4,83-i*4))
            line("b77b47",2,(16+i*4,69-i*4),(29+i*4,82-i*4))
    elif name == "Branch":
        stick(36,54,40,23,5,True)
        stick(61,42,90,39,4,True)
        stick(12,74,56,46,11,True)
        stick(55,47,83,19,7,True)
        line("534338",3,(40,28),(51,16))
        line("8a7662",2,(38,28),(39,22))
    elif name == "Wood":
        stick(19,53,65,24,21)
        stick(36,67,81,38,22)
        stick(23,78,69,49,20)
    elif name == "Laser":
        # Compact dark module, rail mount, raised side panel and red optical lens.
        poly("24292e",(14,48),(50,19),(79,29),(87,55),(49,86),(20,76))
        poly("48515a",(14,48),(50,19),(79,29),(44,58))
        poly("373f46",(14,48),(44,58),(49,86),(20,76))
        poly("626c74",(44,58),(79,29),(87,55),(49,86))
        poly("252a30",(50,57),(77,35),(81,48),(54,69))
        poly("41494e",(27,65),(44,70),(48,82),(31,85),(20,77))
        poly("a12929",(50,23),(66,28),(66,36),(51,42),(43,35))
        poly("ff4c42",(50,25),(61,28),(60,34),(51,38),(46,34))
        line("899399",1.1,(18,47),(50,22),(77,31))
    elif name == "Charcoal":
        def lump(x, y, s, dark, mid, light):
            poly(dark,(x,y+18*s),(x+8*s,y+4*s),(x+28*s,y),(x+46*s,y+8*s),(x+50*s,y+26*s),(x+34*s,y+40*s),(x+10*s,y+38*s))
            poly(mid,(x+8*s,y+16*s),(x+16*s,y+6*s),(x+34*s,y+8*s),(x+40*s,y+22*s),(x+26*s,y+32*s),(x+12*s,y+28*s))
            poly(light,(x+18*s,y+12*s),(x+28*s,y+10*s),(x+32*s,y+18*s),(x+22*s,y+20*s))
        lump(8,28,1.05,"141618","2a2d30","4a4e52")
        lump(42,46,.78,"101214","24272a","3e4246")
        lump(18,58,.62,"181a1c","303438","55595e")
    elif name == "Fibre":
        for dark, light, pairs in (
            ("243628", "4e6a3c", (((48,80),(30,34)),((40,70),(22,48)),((36,62),(18,40)),((42,54),(26,30)),((46,46),(34,24)))),
            ("2c4030", "688850", (((50,76),(72,30)),((56,66),(78,46)),((54,58),(80,38)),((52,50),(74,28)),((50,42),(66,22)))),
            ("314432", "7d9a58", (((44,72),(50,20)),((40,64),(36,28)),((46,58),(58,26)),((42,50),(34,22)),((48,44),(56,18)))),
        ):
            for a, b in pairs:
                line(dark, 1.4, a, b)
                line(light, .7, a, ((a[0]+b[0])*.5, (a[1]+b[1])*.5))
    elif name == "Torch":
        stick(46,86,52,28,11)
        line("3d2a1c",8,(48,34),(54,22))
        for r, c in [(16,"c45a18"),(11,"ef8a2a"),(7,"ffd27a"),(3,"fff3c4")]:
            brush.ellipse(((51-r)*4,(18-r)*4,(51+r)*4,(18+r)*4),"#"+c)
    elif name == "CookedBerries":
        for pts in [((49,47),(28,42),(14,18),(38,21)),
                    ((49,47),(48,22),(71,8),(67,33)),
                    ((53,45),(69,28),(92,24),(77,43))]:
            poly("3f5a28",*pts)
            poly("6d8a38",*pts[:3])
        for x,y in [(29,50),(52,43),(73,55),(41,71),(52,60)]:
            for dx,dy,r,c in [(0,1,15,"3a120c"),(0,-1,14,"6a2418"),(-2,-3,11,"a33a22"),
                               (-5,-6,6,"d4653a"),(-7,-7,2,"f0c08a"),(3,-6,2.5,"4a1810")]:
                brush.ellipse(((x+dx-r)*4,(y+dy-r)*4,(x+dx+r)*4,(y+dy+r)*4),"#"+c)
    elif name == "Meat":
        poly("6a2420",(22,58),(38,28),(72,22),(86,48),(70,78),(30,80))
        poly("a33a32",(30,54),(44,32),(70,28),(80,48),(66,72),(34,74))
        poly("d46558",(42,46),(58,36),(68,48),(54,60))
        line("f0c08a",2,(48,42),(60,40))
    elif name == "CookedMeat":
        poly("3a2218",(22,58),(38,28),(72,22),(86,48),(70,78),(30,80))
        poly("6a3a22",(30,54),(44,32),(70,28),(80,48),(66,72),(34,74))
        poly("8a5230",(42,46),(58,36),(68,48),(54,60))
        line("c48a4a",2,(36,50),(74,46))
        line("c48a4a",2,(38,62),(72,58))
    elif name == "Spear":
        stick(22,86,78,18,8)
        poly("6d7278",(70,12),(88,22),(76,40),(62,28))
        poly("c5c8cc",(72,16),(84,22),(76,32))
    elif name == "Arrow":
        line("5a3a22",3,(18,78),(78,22))
        line("c4a06a",1.4,(20,76),(76,24))
        poly("6d7278",(74,16),(90,20),(80,34),(68,26))
        poly("d8c8a8",(16,72),(28,84),(22,88),(12,78))
    elif name == "Bow":
        line("3d2a1c",7,(28,18),(22,50),(28,82))
        line("8a5a34",5,(30,20),(24,50),(30,80))
        line("c49a62",2,(32,24),(27,50),(32,76))
        line("d8c8a8",1.4,(30,20),(72,50),(30,80))
        line("5c3a22",3,(70,50),(86,50))
    elif name == "Pistol":
        poly("3a3d42",(18,58),(28,42),(62,38),(78,44),(80,54),(62,58),(40,62),(22,66))
        poly("6a7078",(28,42),(62,38),(78,44),(70,50),(40,52))
        poly("2a2420",(22,66),(40,62),(46,84),(28,88),(18,78))
        poly("8a5a34",(24,70),(38,66),(42,82),(28,84))
        poly("1c1e22",(70,46),(86,48),(86,54),(70,54))
        line("c5c8cc",1.4,(34,46),(68,44))
    elif name == "Bullet":
        poly("8a6a32",(42,18),(58,18),(62,34),(38,34))
        poly("c4a05a",(44,20),(56,20),(58,32),(42,32))
        poly("6d7278",(38,34),(62,34),(60,78),(40,78))
        poly("d8c8a8",(44,38),(56,38),(54,70),(46,70))
        poly("3a3d42",(40,78),(60,78),(56,86),(44,86))
    elif name == "Rifle":
        poly("5c3a22",(14,58),(28,50),(46,52),(48,70),(30,78),(16,72))
        poly("3a3d42",(28,46),(78,40),(90,46),(88,54),(46,58),(30,56))
        poly("6a7078",(34,44),(76,40),(86,46),(74,50),(40,52))
        poly("2a2d32",(78,42),(96,44),(96,50),(78,50))
        poly("1c1e22",(48,56),(58,56),(56,72),(46,72))
        line("c5c8cc",1.4,(40,46),(82,42))
    elif name == "RifleRound":
        poly("8a6a32",(40,14),(60,14),(64,32),(36,32))
        poly("c4a05a",(42,16),(58,16),(60,30),(40,30))
        poly("6d7278",(36,32),(64,32),(62,82),(38,82))
        poly("d8c8a8",(44,36),(56,36),(54,74),(46,74))
        poly("3a3d42",(38,82),(62,82),(58,90),(42,90))
    elif name == "Bandage":
        poly("d9c7a4",(18,28),(78,18),(86,42),(26,54))
        poly("f3ead6",(22,32),(74,24),(80,40),(28,50))
        poly("c4b08a",(30,46),(82,36),(88,62),(36,72))
        poly("efe4cc",(34,50),(78,42),(82,58),(38,66))
        line("b08968",2,(40,38),(58,34))
        line("b08968",2,(46,56),(66,52))
    elif name in ("Mushrooms","CookedMushrooms"):
        cooked = name == "CookedMushrooms"
        def bolete(x, y, s, lean=0):
            stem = "6a4a32" if cooked else "d8c8a4"
            stem_dark = "3a2818" if cooked else "b8a078"
            cap = "4a2818" if cooked else "8a4a28"
            cap_mid = "6a3a22" if cooked else "b86a38"
            cap_light = "8a5230" if cooked else "d49258"
            pore = "3a2418" if cooked else "c4a070"
            brush.ellipse(((x-11*s)*4,(y+8*s)*4,(x+11*s)*4,(y+28*s)*4),"#"+stem_dark)
            brush.ellipse(((x-9*s)*4,(y+6*s)*4,(x+9*s)*4,(y+27*s)*4),"#"+stem)
            brush.ellipse(((x-22*s)*4,(y-10*s)*4,(x+22*s)*4,(y+12*s)*4),"#"+cap)
            brush.ellipse(((x-18*s)*4,(y-12*s)*4,(x+16*s)*4,(y+6*s)*4),"#"+cap_mid)
            brush.ellipse(((x-10*s)*4,(y-11*s)*4,(x+4*s)*4,(y-2*s)*4),"#"+cap_light)
            brush.ellipse(((x-16*s)*4,(y+2*s)*4,(x+16*s)*4,(y+10*s)*4),"#"+pore)
            if cooked:
                line("2a1810",1.4,(x-12*s,y-2*s),(x+12*s,y+1*s))
                line("2a1810",1.4,(x-10*s,y+3*s),(x+11*s,y+6*s))
        bolete(34,46,1.05)
        bolete(68,58,.78)
        bolete(50,72,.62)
    elif name == "Berries":
        for pts in [((49,47),(28,42),(14,18),(38,21)),
                    ((49,47),(48,22),(71,8),(67,33)),
                    ((53,45),(69,28),(92,24),(77,43))]:
            poly("548442",*pts)
            poly("9cbc50",*pts[:3])
            line("cbd77f",1,pts[0],pts[2])
        for x,y in [(29,50),(52,43),(73,55),(41,71),(52,60)]:
            for dx,dy,r,c in [(0,1,15,"54172b"),(0,-1,14,"962039"),(-2,-3,11,"cf3042"),
                               (-5,-6,6,"eb4e52"),(-7,-7,2,"ffc1a1"),(3,-6,2.5,"651528")]:
                brush.ellipse(((x+dx-r)*4,(y+dy-r)*4,(x+dx+r)*4,(y+dy+r)*4),"#"+c)
    elif name in ("Pistol","ArmyPistol","CivilianPistol","PolicePistol","Revolver"):
        poly("2f3338",(18,58),(28,42),(62,38),(78,46),(74,58),(58,62),(30,64))
        poly("5a4634",(30,62),(46,62),(50,86),(28,86))
        poly("8a9096",(62,40),(86,44),(86,52),(64,50))
        if name == "Revolver":
            brush.ellipse((168,168,248,248),"#3a3d42")
            brush.ellipse((184,184,232,232),"#6a7078")
    elif name in ("Rifle","ArmySniper","PoliceSniper","PrecisionSniper","HeavySniper","Rifle545","Rifle556","Rifle556Proto","Rifle939","Bullpup","Lmg","Hmg","ArmySmg","CivilianSmg","PoliceSmg","SpecialSmg","TacticalSmg","ArmyShotgun","PoliceShotgun","PumpShotgun","AssaultShotgun","RocketLauncher","RocketLauncherB"):
        long = name.endswith("Sniper") or name in ("Rifle","HeavySniper","PrecisionSniper","Lmg","Hmg","RocketLauncher","RocketLauncherB")
        poly("2c3036",(8,52),(22,44),(78 if long else 70,42),(92,50),(88,60),(20,62))
        poly("5a4634",(18,58),(34,58),(30,82),(12,80))
        poly("8a9096",(70,44),(96,46),(96,54),(72,54))
        if "Shotgun" in name or name == "PumpShotgun":
            poly("6a4a32",(40,58),(62,58),(60,70),(38,70))
        if name.startswith("Rocket"):
            poly("6a3030",(78,40),(96,46),(96,56),(78,60))
    elif name in ("CombatAxe","CombatKnife","FlickKnife","Karambit","Kukri","Machete","ThrowingKnife","Bayonet545","Bayonet556","SapperShovel","SapperShovelB"):
        stick(22,84,58,28,8)
        poly("c5c2b8",(52,18),(78,28),(70,48),(48,36))
        poly("8a9096",(52,18),(78,28),(64,32))
    elif name in ("FragGrenade","SmokeGrenade","StunGrenade","Molotov","C4","AntiTankMine","InfantryMine","Rocket"):
        if name == "Molotov":
            poly("6a8a4a",(40,28),(60,28),(64,78),(36,78))
            poly("c45a28",(44,18),(56,18),(54,30),(46,30))
        elif name == "C4":
            poly("cfc6a0",(22,34),(78,34),(78,70),(22,70))
            poly("3a3d42",(44,42),(56,42),(56,62),(44,62))
        elif "Mine" in name:
            brush.ellipse((80,140,320,280),"#3f4638")
            brush.ellipse((120,168,280,252),"#6a7058")
        elif name == "Rocket":
            poly("6a3030",(28,42),(78,42),(88,50),(78,58),(28,58))
        else:
            brush.ellipse((120,100,280,280),"#3f4a38")
            poly("8a9096",(46,22),(54,22),(56,40),(44,40))
    elif name in ("Bullet","RifleRound","Ammo380","Ammo357","Ammo45","Ammo57","Ammo545","Ammo556","Ammo762","Ammo939","Ammo300","Ammo50","Buckshot","Slug"):
        poly("c4a05a",(42,28),(58,28),(62,78),(38,78))
        poly("d8c48a",(44,22),(56,22),(58,32),(42,32))
        poly("8a6a32",(40,70),(60,70),(58,82),(42,82))
    else:
        stick(18,83,73,13,10)
        if name == "Axe":
            poly("807f76",(39,12),(66,15),(88,40),(72,59),(52,32),(36,25))
            poly("c8c4b6",(39,12),(66,15),(88,40),(65,26))
            poly("4b4b47",(52,32),(65,26),(88,40),(72,59))
        else:
            poly("beb9a9",(22,13),(58,15),(82,32),(89,62),(68,38),(47,24))
            poly("757369",(22,13),(54,19),(78,36),(89,62),(68,38),(47,24))
        for i in range(3):
            line("bd935d",3,(51+i*4,29+i*3),(65+i*4,16+i*3))
    shadow = Image.new("RGBA",art.size)
    shadow.paste((0,0,0,185),(0,11,400,411),art.getchannel("A").filter(ImageFilter.GaussianBlur(9)))
    Image.alpha_composite(shadow,art).resize((128,128),Image.Resampling.LANCZOS).save(output/(name+".png"))
