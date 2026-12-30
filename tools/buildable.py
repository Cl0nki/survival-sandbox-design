"""Build the HTML overview of every placeable woodland piece.

Reads Game/Assets/Woodland/Core/WoodlandBuildCatalog.cs as the source of truth.
Re-run after adding a catalog entry; new kinds are marked until the next run
that records them in docs/buildable/seen.json.

    python -B tools/buildable.py
    python -B tools/buildable.py --thumbs
    python -B tools/buildable.py --watch
"""
from __future__ import annotations

import argparse
import html
import json
import re
import subprocess
import sys
import time
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
CATALOG = ROOT / "Game" / "Assets" / "Woodland" / "Core" / "WoodlandBuildCatalog.cs"
SITES = ROOT / "Game" / "Assets" / "Woodland" / "Core" / "WoodlandSites.cs"
SIGHT = ROOT / "Game" / "Assets" / "Woodland" / "Core" / "WoodlandSight.cs"
BUILD_UI = ROOT / "Game" / "Assets" / "Woodland" / "WoodlandBuildUI.cs"
OUT_DIR = ROOT / "docs" / "buildable"
SEEN = OUT_DIR / "seen.json"
THUMBS = ROOT / "Game" / "Builds" / "Buildable" / "thumbs"
BLENDER = Path(r"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe")
THUMB_SCRIPT = Path(__file__).with_name("buildable_thumbs.py")

PIECE = re.compile(
    r'new\(\s*SiteKind\.(\w+)\s*,\s*"([^"]*)"\s*,\s*"([^"]*)"\s*,\s*"([^"]*)"\s*,'
    r"\s*new\(([^)]+)\)\s*,\s*([^,]+)\s*,\s*BuildTab\.(\w+)\s*,\s*BuildRole\.(\w+)"
    r"(?:\s*,\s*([^)]+))?\s*\)"
)
TAB_LABEL = re.compile(r'(?:Tab|Category)\(BuildTab\.(\w+)\s*,\s*"([^"]+)"')
WALL_OPTION = re.compile(r'(?:WallOption|Wall)\(SiteAction\.(\w+)\s*,\s*"([^"]*)"(?:\s*,\s*"([^"]*)")?\)')
WALL_HINT = {
    "FitDoor": "Leere Türöffnung wählen",
    "FitGlass": "Leere Fensteröffnung wählen",
    "FitBars": "Leere Fensteröffnung wählen",
    "RemoveInsert": "Tür, Glas oder Gitter ausbauen",
}
SIGHT_CONST = re.compile(r"(\w+)\s*=\s*([0-9.]+)")
SWITCH_ARM = re.compile(
    r"((?:SiteKind\.\w+(?:\s+or\s+SiteKind\.\w+)*)|_)\s*=>\s*(\d+)"
)
MATERIAL_ARM = re.compile(
    r"SiteKind\.(\w+)(?:\s+or\s+SiteKind\.(\w+))?\s*=>\s*Item\.(\w+)"
)

ROLE_LABEL = {
    "Structure": "Bauwerk",
    "Furniture": "Möbel",
    "Storage": "Lager",
    "Bed": "Schlafstelle",
    "Light": "Licht",
    "Defense": "Schutz",
    "Gate": "Tor",
}
MATERIAL_LABEL = {"Fibre": "Fasern", "Stone": "Stein", "Wood": "Holz", "None": ""}
WALL_MESH = {
    "CutDoor": "SM_Wall_Lvl_1",
    "CutWindow": "SM_Wall_Lvl_1",
    "FitDoor": "SM_Door_With_Step",
    "FitGlass": "SM_Window_Lvl_1",
    "FitBars": "SM_Wall_Lvl_1",
    "RemoveInsert": "SM_Wall_Lvl_1",
    "Repair": "SM_Wall_Lvl_1",
}
AUTO_PIECES = [
    {
        "id": "Deck",
        "title": "Flachdach / Geschossdecke",
        "hint": "Automatisch",
        "mesh": "SM_Floor_Lvl_1",
        "tab": "Auto",
        "role": "Structure",
        "note": "Ein geschlossener Raum erhält das Dach ohne eigenen Plan. Darüber wird es zum Boden der nächsten Etage.",
    },
    {
        "id": "Roof",
        "title": "Abschlussdach",
        "hint": "Automatisch",
        "mesh": "SM_Roof_Lvl_1",
        "tab": "Auto",
        "role": "Structure",
        "note": "Das vierte Geschoss schließt mit dem Dach. Darüber endet der Ausbau.",
    },
]


def read(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def number(text: str) -> float:
    token = text.strip()
    grid = {
        "WoodlandGrid.Size": 4 / 3,
        "WoodlandGrid.Half": 2 / 3,
        "WoodlandGrid.LegacySize": 4,
    }
    if token in grid:
        return grid[token]
    return float(token.rstrip("fF"))


def sight_values() -> dict[str, float]:
    values = {}
    for name, raw in SIGHT_CONST.findall(read(SIGHT)):
        values[name] = float(raw)
    return values


def fitted_size(kind: str, footprint: str, height: str) -> tuple[float, float, float]:
    width, depth = [number(part) * 2 for part in footprint.split(",")]
    tall = number(height)
    # Matches the in-game crate scale so three fit side by side on one foundation.
    if kind == "BoxA":
        width, depth, tall = round(width * 0.88, 4), round(depth * 0.88, 4), round(tall * 0.88, 4)
    return width, depth, tall


def light_value(expr: str | None, sights: dict[str, float]) -> float:
    if not expr:
        return 0.0
    expr = expr.strip().split(",", 1)[0].strip()
    if not expr or expr.startswith("cells:"):
        return 0.0
    if expr.startswith("WoodlandSight."):
        return sights.get(expr.split(".", 1)[1], 0.0)
    return number(expr)


def parse_switch(block: str) -> tuple[dict[str, int], int]:
    costs: dict[str, int] = {}
    default = 0
    for arm, amount in SWITCH_ARM.findall(block):
        value = int(amount)
        if arm == "_":
            default = value
            continue
        for kind in re.findall(r"SiteKind\.(\w+)", arm):
            costs[kind] = value
    return costs, default


def parse_costs() -> dict:
    text = read(SITES)
    wood_block = re.search(r"ListedWood =>.*?switch\s*\{(.*?)\};", text, re.S)
    other_block = re.search(r"ListedOther =>.*?switch\s*\{(.*?)\};", text, re.S)
    material_block = re.search(r"Material => Kind switch\s*\{(.*?)\};", text, re.S)
    wood, wood_default = parse_switch(wood_block.group(1) if wood_block else "")
    other, other_default = parse_switch(other_block.group(1) if other_block else "")
    materials = {}
    if material_block:
        for first, second, item in MATERIAL_ARM.findall(material_block.group(1)):
            materials[first] = item
            if second:
                materials[second] = item
    charge = "ChargeMaterials = true" in read(CATALOG)
    return {
        "charge": charge,
        "wood": wood,
        "wood_default": wood_default or 3,
        "other": other,
        "other_default": other_default,
        "materials": materials,
    }


def piece_cost(kind: str, costs: dict) -> dict:
    wood = costs["wood"].get(kind, costs["wood_default"])
    other = costs["other"].get(kind, costs["other_default"])
    material = costs["materials"].get(kind, "None")
    return {"wood": wood, "other": other, "material": material}


def parse_catalog() -> dict:
    sights = sight_values()
    costs = parse_costs()
    tabs = dict(TAB_LABEL.findall(read(BUILD_UI)))
    tabs.setdefault("Parts", "Bauteile")
    tabs.setdefault("Walls", "Wände")
    tabs.setdefault("Stairs", "Treppen")
    tabs.setdefault("Furniture", "Möbel")
    tabs.setdefault("Storage", "Lager")
    tabs.setdefault("Lighting", "Feuer & Licht")
    tabs.setdefault("Fences", "Zäune & Tore")
    tabs.setdefault("Defense", "Schutz")
    tabs["Auto"] = "Automatisch"
    tabs["Props"] = "Zurückgestellt"
    def read_pieces(block: str, source: str) -> list[dict]:
        items = []
        for match in PIECE.finditer(block):
            kind, title, hint, mesh, footprint, height, tab, role, light = match.groups()
            width, depth, tall = fitted_size(kind, footprint, height)
            items.append(
                {
                    "id": kind,
                    "title": title,
                    "hint": hint,
                    "mesh": mesh,
                    "width": width,
                    "depth": depth,
                    "height": tall,
                    "tab": tab,
                    "role": role,
                    "light": light_value(light, sights),
                    "cost": piece_cost(kind, costs),
                    "source": source,
                }
            )
        return items

    catalog = read(CATALOG)
    pieces_block = re.search(r"Pieces\s*=\s*\{(.*?)\};", catalog, re.S)
    props_block = re.search(r"Props\s*=\s*\{(.*?)\};", catalog, re.S)
    pieces = read_pieces(pieces_block.group(1) if pieces_block else catalog, "catalog")
    props = read_pieces(props_block.group(1), "props") if props_block else []
    walls = []
    for action, title, hint in WALL_OPTION.findall(read(BUILD_UI)):
        walls.append(
            {
                "id": f"Wall:{action}",
                "title": title,
                "hint": hint or WALL_HINT.get(action, ""),
                "mesh": WALL_MESH.get(action, "SM_Wall_Lvl_1"),
                "tab": "Walls",
                "role": "Structure",
                "source": "walls",
                "cost": {"wood": 1 if action == "Repair" else 0, "other": 0, "material": "None"},
            }
        )
    auto = []
    for item in AUTO_PIECES:
        auto.append({**item, "source": "auto", "cost": {"wood": 0, "other": 0, "material": "None"}, "light": 0})
    return {"charge": costs["charge"], "tabs": tabs, "pieces": pieces, "walls": walls, "auto": auto, "props": props}


def load_seen() -> set[str]:
    if not SEEN.exists():
        return set()
    data = json.loads(SEEN.read_text(encoding="utf-8"))
    return set(data.get("ids", []))


def save_seen(ids: list[str]) -> None:
    SEEN.write_text(json.dumps({"ids": ids}, indent=2) + "\n", encoding="utf-8")


def missing_thumbs(meshes: list[str]) -> list[str]:
    missing = []
    for mesh in meshes:
        if not mesh:
            continue
        dest = THUMBS / f"{mesh}.png"
        if not dest.exists() or dest.stat().st_size == 0:
            missing.append(mesh)
    return missing


def render_thumbs(meshes: list[str]) -> None:
    needed = missing_thumbs(meshes)
    if not needed:
        return
    if not BLENDER.exists():
        print("Blender fehlt, Vorschaubilder werden übersprungen:", BLENDER)
        return
    cmd = [str(BLENDER), "--background", "--python", str(THUMB_SCRIPT), "--", *needed]
    print("Rendere", len(needed), "Vorschaubilder")
    subprocess.run(cmd, check=True)


def thumb_src(mesh: str) -> str:
    if not mesh:
        return ""
    path = THUMBS / f"{mesh}.png"
    if path.exists():
        rel = Path("../../Game/Builds/Buildable/thumbs") / f"{mesh}.png"
        return rel.as_posix()
    return ""


def cost_text(item: dict, charge: bool) -> str:
    cost = item.get("cost") or {}
    wood = cost.get("wood", 0)
    other = cost.get("other", 0)
    material = MATERIAL_LABEL.get(cost.get("material", "None"), "")
    parts = []
    if wood:
        parts.append(f"{wood} Holz")
    if other and material:
        parts.append(f"{other} {material}")
    designed = " + ".join(parts) if parts else "Kostenlos"
    if not charge and item.get("source") == "catalog":
        return f"Jetzt kostenlos · Planwert {designed}" if parts else "Kostenlos"
    return designed


def card(item: dict, charge: bool, fresh: set[str]) -> str:
    ident = item["id"]
    title = html.escape(item["title"])
    hint = html.escape(item.get("hint") or "")
    mesh = html.escape(item.get("mesh") or "eigene Geometrie")
    role = html.escape(ROLE_LABEL.get(item.get("role", ""), item.get("role", "")))
    kind = html.escape(ident)
    src = thumb_src(item.get("mesh") or "")
    image = (
        f'<img src="{html.escape(src)}" alt="{title}">'
        if src
        else f'<div class="placeholder">{mesh}</div>'
    )
    meta = []
    if item.get("width"):
        meta.append(f'{item["width"]:g} × {item["depth"]:g} m')
    if item.get("height"):
        meta.append(f'{item["height"]:g} m hoch')
    if item.get("light"):
        meta.append(f'Licht {item["light"]:g} m')
    meta.append(cost_text(item, charge))
    if item.get("note"):
        meta.append(item["note"])
    badge = '<span class="badge">Neu</span>' if ident in fresh else ""
    search = html.escape(" ".join([item["title"], item.get("hint") or "", ident, item.get("mesh") or "", role]).lower())
    return f"""<article class="card" data-tab="{html.escape(item["tab"])}" data-search="{search}">
  <div class="shot">{image}{badge}</div>
  <h3>{title}</h3>
  <p class="hint">{hint}</p>
  <p class="meta">{html.escape(" · ".join(meta))}</p>
  <p class="ids">{kind} · {mesh} · {role}</p>
</article>"""


def section(tab: str, label: str, items: list[dict], charge: bool, fresh: set[str]) -> str:
    if not items:
        return ""
    cards = "\n".join(card(item, charge, fresh) for item in items)
    return f"""<section data-section="{html.escape(tab)}">
  <h2>{html.escape(label)} <span>{len(items)}</span></h2>
  <div class="grid">
{cards}
  </div>
</section>"""


def write_html(data: dict, fresh: set[str]) -> Path:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    grouped: dict[str, list[dict]] = {}
    for piece in data["pieces"]:
        grouped.setdefault(piece["tab"], []).append(piece)
    grouped["Walls"] = data["walls"]
    grouped["Auto"] = data["auto"]
    grouped["Props"] = [{**item, "tab": "Props"} for item in data.get("props", [])]
    order = ["Parts", "Walls", "Stairs", "Furniture", "Storage", "Lighting", "Fences", "Defense", "Auto", "Props"]
    sections = "\n".join(
        section(tab, data["tabs"].get(tab, tab), grouped.get(tab, []), data["charge"], fresh)
        for tab in order
    )
    filters = ['<button type="button" data-filter="all" class="on">Alle</button>']
    for tab in order:
        if grouped.get(tab):
            filters.append(
                f'<button type="button" data-filter="{html.escape(tab)}">{html.escape(data["tabs"].get(tab, tab))}</button>'
            )
    total = len(data["pieces"]) + len(data["walls"]) + len(data["auto"])
    held = len(data.get("props", []))
    charge = "Materialkosten sind eingeschaltet." if data["charge"] else "Im aktuellen Waldtest sind die Katalogteile kostenlos. Die Planwerte bleiben sichtbar."
    new_note = f"{len(fresh)} neu seit dem letzten Lauf." if fresh else "Keine neuen Einträge seit dem letzten Lauf."
    page = f"""<!DOCTYPE html>
<html lang="de">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <title>Baubare Teile</title>
  <style>
    :root {{ color-scheme: dark; }}
    body {{ margin: 0; font: 15px/1.45 "Segoe UI", sans-serif; background: #1c2118; color: #e8eedc; }}
    header {{ position: sticky; top: 0; z-index: 2; padding: 20px 24px 16px; background: #1c2118ee; border-bottom: 1px solid #3b4632; }}
    h1 {{ margin: 0 0 6px; font-size: 28px; }}
    h2 {{ margin: 28px 0 12px; font-size: 18px; }}
    h2 span {{ color: #9aaa86; font-weight: 500; }}
    h3 {{ margin: 10px 0 4px; font-size: 16px; }}
    p {{ margin: 0; }}
    .lead, .hint, .ids, .meta {{ color: #b7c2a6; }}
    .ids {{ font-size: 12px; margin-top: 6px; word-break: break-all; }}
    .toolbar {{ display: flex; flex-wrap: wrap; gap: 8px; margin-top: 14px; align-items: center; }}
    input {{ flex: 1 1 220px; min-width: 180px; padding: 8px 10px; border: 1px solid #3b4632; background: #262d20; color: inherit; }}
    button {{ padding: 7px 10px; border: 1px solid #3b4632; background: #262d20; color: inherit; cursor: pointer; }}
    button.on {{ background: #3d4d32; }}
    main {{ padding: 8px 24px 40px; }}
    .grid {{ display: grid; grid-template-columns: repeat(auto-fill, minmax(210px, 1fr)); gap: 14px; }}
    .card {{ background: #262d20; padding: 10px; }}
    .shot {{ position: relative; height: 150px; background: #151910; display: grid; place-items: center; }}
    .shot img {{ width: 100%; height: 150px; object-fit: contain; }}
    .placeholder {{ color: #9aaa86; font-size: 12px; padding: 8px; text-align: center; }}
    .badge {{ position: absolute; top: 8px; right: 8px; background: #d7c27a; color: #1c2118; font-size: 11px; padding: 2px 6px; }}
    .card.hide, section.hide {{ display: none; }}
  </style>
</head>
<body>
  <header>
    <h1>Baubare Teile</h1>
    <p class="lead">{total} baubare Einträge aus dem Baukatalog, den Wandaktionen und den automatischen Dächern. {held} zurückgestellte Teile bleiben als spätere Deko erhalten. {html.escape(charge)} {html.escape(new_note)}</p>
    <div class="toolbar">
      <input id="q" type="search" placeholder="Suchen nach Name, Kennung oder Mesh">
      {"".join(filters)}
    </div>
  </header>
  <main>
{sections}
  </main>
  <script>
    const query = document.getElementById("q");
    const buttons = [...document.querySelectorAll("button[data-filter]")];
    let tab = "all";
    function apply() {{
      const text = query.value.trim().toLowerCase();
      document.querySelectorAll(".card").forEach(card => {{
        const tabOk = tab === "all" || card.dataset.tab === tab;
        const textOk = !text || card.dataset.search.includes(text);
        card.classList.toggle("hide", !(tabOk && textOk));
      }});
      document.querySelectorAll("section").forEach(section => {{
        section.classList.toggle("hide", ![...section.querySelectorAll(".card")].some(card => !card.classList.contains("hide")));
      }});
    }}
    buttons.forEach(button => button.addEventListener("click", () => {{
      tab = button.dataset.filter;
      buttons.forEach(item => item.classList.toggle("on", item === button));
      apply();
    }}));
    query.addEventListener("input", apply);
  </script>
</body>
</html>
"""
    path = OUT_DIR / "index.html"
    path.write_text(page, encoding="utf-8")
    (OUT_DIR / "catalog.json").write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return path


def generate(thumbs: bool) -> tuple[Path, list[str]]:
    data = parse_catalog()
    if not data["pieces"]:
        raise SystemExit(f"Keine Katalogteile in {CATALOG}")
    ids = [item["id"] for item in data["pieces"] + data["walls"] + data["auto"] + data.get("props", [])]
    previous = load_seen()
    fresh = set(ids) - previous if previous else set()
    meshes = []
    for item in data["pieces"] + data["walls"] + data["auto"] + data.get("props", []):
        mesh = item.get("mesh") or ""
        if mesh and mesh not in meshes:
            meshes.append(mesh)
    if thumbs:
        render_thumbs(meshes)
    path = write_html(data, fresh)
    save_seen(ids)
    print(f"{len(data['pieces'])} Katalogteile, {len(data['walls'])} Wandaktionen, {len(data['auto'])} automatische Teile, {len(data.get('props', []))} zurückgestellt")
    if fresh:
        print("Neu:", ", ".join(sorted(fresh)))
    print(path)
    return path, meshes


def watch(thumbs: bool) -> None:
    stamps = {}
    files = [CATALOG, SITES, BUILD_UI, SIGHT]
    while True:
        changed = False
        for path in files:
            stamp = path.stat().st_mtime
            if stamps.get(path) != stamp:
                stamps[path] = stamp
                changed = True
        if changed:
            generate(thumbs)
        time.sleep(1)


def main() -> None:
    parser = argparse.ArgumentParser(description="HTML-Übersicht der baubaren Waldteile erzeugen")
    parser.add_argument("--thumbs", action="store_true", help="fehlende Vorschaubilder mit Blender rendern")
    parser.add_argument("--watch", action="store_true", help="Katalog beobachten und die Seite neu schreiben")
    args = parser.parse_args()
    if args.watch:
        watch(args.thumbs)
        return
    generate(args.thumbs)


if __name__ == "__main__":
    try:
        main()
    except subprocess.CalledProcessError as error:
        sys.exit(error.returncode)
