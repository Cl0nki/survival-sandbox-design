"""Local sound bank for woodland actions. Browse the bought ithappy packs, preview, tune, apply."""
from __future__ import annotations

import argparse
import json
import mimetypes
import os
import re
import struct
import sys
import threading
import webbrowser
import zipfile
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import parse_qs, unquote, urlparse

ROOT = Path(__file__).resolve().parents[1]
PACK_DIR = ROOT / "assets" / "sound"
BANK_PATH = ROOT / "Game" / "Assets" / "Resources" / "WoodlandSoundBank.json"
CLIP_DIR = ROOT / "Game" / "Assets" / "Resources" / "WoodlandSound"
WEB_DIR = Path(__file__).resolve().parent / "soundbank"
PACKS = (
    ("Nature_Sound_FX.zip", "Natur"),
    ("Survival_Sound_FX.zip", "Überleben"),
    ("Industrial_Sound_FX.zip", "Industrie"),
    ("Military_Sound_FX.zip", "Militär"),
)
HOST = "127.0.0.1"
PORT = 8765

_lock = threading.Lock()
_catalog = None
_zips: dict[str, zipfile.ZipFile] = {}


def pack_file(name: str) -> Path:
    path = (PACK_DIR / name).resolve()
    if path.parent != PACK_DIR.resolve() or path.suffix.lower() != ".zip" or not path.is_file():
        raise FileNotFoundError(name)
    return path


def open_zip(name: str) -> zipfile.ZipFile:
    pack_file(name)
    with _lock:
        handle = _zips.get(name)
        if handle is None:
            handle = zipfile.ZipFile(pack_file(name))
            _zips[name] = handle
        return handle


def wav_info(raw: bytes) -> dict:
    info = {"duration": 0.0, "rate": 0, "channels": 0, "bits": 0}
    if len(raw) < 44 or raw[:4] != b"RIFF":
        return info
    pos = 12
    data_size = 0
    while pos + 8 <= len(raw):
        chunk = raw[pos:pos + 4]
        size = struct.unpack_from("<I", raw, pos + 4)[0]
        if chunk == b"fmt " and size >= 16:
            _fmt, channels, rate, _br, _align, bits = struct.unpack_from("<HHIIHH", raw, pos + 8)
            info.update(rate=rate, channels=channels, bits=bits)
        elif chunk == b"data":
            data_size = size
            break
        pos += 8 + size + (size & 1)
    bytes_per = max(1, info["channels"] * max(1, info["bits"] // 8))
    if info["rate"] and bytes_per:
        info["duration"] = data_size / (info["rate"] * bytes_per)
    return info


def wav_peaks(raw: bytes, buckets: int = 360) -> list[float]:
    if len(raw) < 44 or raw[:4] != b"RIFF":
        return []
    pos = 12
    channels = bits = 0
    data = b""
    while pos + 8 <= len(raw):
        chunk = raw[pos:pos + 4]
        size = struct.unpack_from("<I", raw, pos + 4)[0]
        if chunk == b"fmt " and size >= 16:
            channels = struct.unpack_from("<H", raw, pos + 10)[0]
            bits = struct.unpack_from("<H", raw, pos + 22)[0]
        elif chunk == b"data":
            data = raw[pos + 8:pos + 8 + size]
            break
        pos += 8 + size + (size & 1)
    if channels < 1 or bits not in (16, 24) or not data:
        return []
    stride = bits // 8
    frame = stride * channels
    frames = len(data) // frame
    if frames <= 0:
        return []
    peaks = []
    for i in range(buckets):
        start = frames * i // buckets
        end = max(start + 1, frames * (i + 1) // buckets)
        step = max(1, (end - start) // 48)
        peak = 0.0
        for frame_i in range(start, end, step):
            at = frame_i * frame
            if bits == 16:
                sample = abs(struct.unpack_from("<h", data, at)[0]) / 32768
            else:
                value = data[at] | (data[at + 1] << 8) | (data[at + 2] << 16)
                if value & 0x800000:
                    value -= 0x1000000
                sample = abs(value) / 8388608
            if sample > peak:
                peak = sample
        peaks.append(round(peak, 4))
    return peaks


def clip_id_for(path: str, used: set[str]) -> str:
    stem = Path(path).stem
    base = re.sub(r"[^A-Za-z0-9]+", "", stem) or "Clip"
    if base[0].isdigit():
        base = "Clip" + base
    candidate = base[:40]
    n = 2
    while candidate in used:
        candidate = f"{base[:36]}{n}"
        n += 1
    return candidate


def load_bank() -> dict:
    if not BANK_PATH.is_file():
        return {"clips": [], "cues": []}
    return json.loads(BANK_PATH.read_text(encoding="utf-8"))


def save_bank(bank: dict) -> dict:
    clips = []
    seen = set()
    for clip in bank.get("clips") or []:
        ident = str(clip.get("id") or "").strip()
        pack = str(clip.get("pack") or "").strip()
        path = str(clip.get("path") or "").replace("\\", "/").strip()
        if not ident or ident in seen or not pack or not path or ".." in path:
            continue
        pack_file(pack)
        if path not in open_zip(pack).namelist():
            raise ValueError(f"Clip fehlt im Paket: {pack} / {path}")
        seen.add(ident)
        clips.append({"id": ident, "pack": pack, "path": path})
    cues = []
    known = {clip["id"] for clip in clips}
    for cue in bank.get("cues") or []:
        ident = str(cue.get("id") or "").strip()
        if not ident:
            continue
        chosen = [str(item) for item in (cue.get("clips") or []) if str(item) in known]
        cues.append({
            "id": ident,
            "title": str(cue.get("title") or ident),
            "group": str(cue.get("group") or "Weitere"),
            "hint": str(cue.get("hint") or ""),
            "search": str(cue.get("search") or ""),
            "clips": chosen,
            "volume": clamp(cue.get("volume"), 0, 1, 0.7),
            "pitch": clamp(cue.get("pitch"), 0.5, 2, 1),
            "pitchSpread": clamp(cue.get("pitchSpread"), 0, 0.4, 0),
            "volumeSpread": clamp(cue.get("volumeSpread"), 0, 0.4, 0),
            "start": clamp(cue.get("start"), 0, 30, 0),
            "length": clamp(cue.get("length"), 0, 60, 0),
            "spatial": bool(cue.get("spatial")),
            "range": clamp(cue.get("range"), 4, 64, 32),
            "loop": bool(cue.get("loop")),
        })
    clean = {"clips": clips, "cues": cues}
    BANK_PATH.parent.mkdir(parents=True, exist_ok=True)
    BANK_PATH.write_text(json.dumps(clean, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    return clean


def clamp(value, low, high, fallback):
    try:
        number = float(value)
    except (TypeError, ValueError):
        return fallback
    return max(low, min(high, number))


def extract_bank(bank: dict | None = None) -> int:
    bank = bank or load_bank()
    CLIP_DIR.mkdir(parents=True, exist_ok=True)
    needed = {clip_id for cue in bank.get("cues") or [] for clip_id in cue.get("clips") or []}
    written = 0
    keep = set()
    by_id = {clip["id"]: clip for clip in bank.get("clips") or []}
    for ident in sorted(needed):
        clip = by_id.get(ident)
        if not clip:
            raise ValueError(f"Unbekannter Clip {ident}")
        target = CLIP_DIR / f"{ident}.wav"
        data = open_zip(clip["pack"]).read(clip["path"])
        target.write_bytes(data)
        keep.add(target.name)
        written += 1
    for old in CLIP_DIR.glob("*.wav"):
        if old.name not in keep:
            old.unlink()
    return written


def catalog() -> dict:
    global _catalog
    if _catalog is not None:
        return _catalog
    packs = []
    clips = []
    for zip_name, title in PACKS:
        path = PACK_DIR / zip_name
        if not path.is_file():
            packs.append({"id": zip_name, "title": title, "present": False, "count": 0, "folders": []})
            continue
        folders: dict[str, int] = {}
        count = 0
        with zipfile.ZipFile(path) as handle:
            for entry in handle.namelist():
                if not entry.lower().endswith(".wav") or entry.endswith("/"):
                    continue
                parts = entry.split("/")
                folder = parts[1] if len(parts) > 2 else (parts[0] if len(parts) > 1 else "")
                folders[folder] = folders.get(folder, 0) + 1
                clips.append({
                    "pack": zip_name,
                    "packTitle": title,
                    "path": entry,
                    "folder": folder,
                    "name": Path(entry).stem,
                    "music": folder.lower() == "music",
                })
                count += 1
        packs.append({
            "id": zip_name,
            "title": title,
            "present": True,
            "count": count,
            "folders": [{"id": key, "count": folders[key]} for key in sorted(folders)],
        })
    _catalog = {"packs": packs, "clips": clips}
    return _catalog


def read_clip(pack: str, path: str) -> bytes:
    path = path.replace("\\", "/")
    if ".." in path or path.startswith("/"):
        raise FileNotFoundError(path)
    handle = open_zip(pack)
    if path not in handle.namelist():
        raise FileNotFoundError(path)
    return handle.read(path)


class Handler(BaseHTTPRequestHandler):
    def log_message(self, format, *args):
        sys.stderr.write("%s - %s\n" % (self.address_string(), format % args))

    def send_bytes(self, code: int, body: bytes, content_type: str, cache: str = "no-store"):
        self.send_response(code)
        self.send_header("Content-Type", content_type)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", cache)
        self.end_headers()
        self.wfile.write(body)

    def send_json(self, code: int, payload):
        self.send_bytes(code, json.dumps(payload, ensure_ascii=False).encode("utf-8"), "application/json; charset=utf-8")

    def read_json(self) -> dict:
        length = int(self.headers.get("Content-Length") or 0)
        raw = self.rfile.read(length) if length else b"{}"
        return json.loads(raw.decode("utf-8"))

    def do_GET(self):
        parsed = urlparse(self.path)
        route = unquote(parsed.path)
        query = parse_qs(parsed.query)
        try:
            if route in ("/", "/index.html"):
                return self.serve_file(WEB_DIR / "index.html")
            if route.startswith("/static/"):
                return self.serve_file(WEB_DIR / route[len("/static/"):])
            if route == "/api/catalog":
                return self.send_json(200, catalog())
            if route == "/api/bank":
                return self.send_json(200, load_bank())
            if route == "/api/wav":
                pack = query.get("pack", [""])[0]
                path = query.get("path", [""])[0]
                data = read_clip(pack, path)
                return self.send_bytes(200, data, "audio/wav", "private, max-age=3600")
            if route == "/api/wave":
                pack = query.get("pack", [""])[0]
                path = query.get("path", [""])[0]
                raw = read_clip(pack, path)
                info = wav_info(raw)
                info["peaks"] = wav_peaks(raw)
                return self.send_json(200, info)
            if route == "/api/status":
                extracted = len(list(CLIP_DIR.glob("*.wav"))) if CLIP_DIR.is_dir() else 0
                return self.send_json(200, {
                    "bank": str(BANK_PATH),
                    "clips": extracted,
                    "packs": [name for name, _ in PACKS if (PACK_DIR / name).is_file()],
                })
            self.send_json(404, {"error": "Nicht gefunden"})
        except FileNotFoundError:
            self.send_json(404, {"error": "Datei fehlt"})
        except Exception as error:
            self.send_json(500, {"error": str(error)})

    def do_PUT(self):
        if urlparse(self.path).path != "/api/bank":
            return self.send_json(404, {"error": "Nicht gefunden"})
        try:
            bank = save_bank(self.read_json())
            self.send_json(200, bank)
        except Exception as error:
            self.send_json(400, {"error": str(error)})

    def do_POST(self):
        if urlparse(self.path).path != "/api/apply":
            return self.send_json(404, {"error": "Nicht gefunden"})
        try:
            bank = save_bank(self.read_json())
            written = extract_bank(bank)
            self.send_json(200, {"ok": True, "clips": written, "bank": bank})
        except Exception as error:
            self.send_json(400, {"error": str(error)})

    def serve_file(self, path: Path):
        path = path.resolve()
        if WEB_DIR.resolve() not in path.parents and path != WEB_DIR.resolve():
            return self.send_json(404, {"error": "Nicht gefunden"})
        if not path.is_file():
            return self.send_json(404, {"error": "Nicht gefunden"})
        content_type = mimetypes.guess_type(path.name)[0] or "application/octet-stream"
        if path.suffix == ".js":
            content_type = "text/javascript; charset=utf-8"
        elif path.suffix == ".css":
            content_type = "text/css; charset=utf-8"
        elif path.suffix == ".html":
            content_type = "text/html; charset=utf-8"
        self.send_bytes(200, path.read_bytes(), content_type)


def serve(open_browser: bool):
    missing = [name for name, _ in PACKS if not (PACK_DIR / name).is_file()]
    if missing:
        print("Fehlende Pakete:", ", ".join(missing), file=sys.stderr)
    httpd = None
    port = PORT
    for port in range(PORT, PORT + 12):
        try:
            httpd = ThreadingHTTPServer((HOST, port), Handler)
            break
        except OSError:
            continue
    if httpd is None:
        raise SystemExit("Kein freier Port für die Klangbank.")
    url = f"http://{HOST}:{port}/"
    print(f"Klangbank: {url}")
    print("Aktionen links, Pakete rechts. Übernehmen schreibt die Clips ins Spiel.")
    if open_browser:
        webbrowser.open(url)
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        print("\nKlangbank beendet.")


def main():
    parser = argparse.ArgumentParser(description="Klangbank für Survival-Aktionen")
    parser.add_argument("--extract", action="store_true", help="Clips aus der Bank nach WoodlandSound kopieren")
    parser.add_argument("--no-browser", action="store_true")
    args = parser.parse_args()
    if args.extract:
        count = extract_bank()
        print(f"Extracted {count} clips to {CLIP_DIR}")
        return
    serve(open_browser=not args.no_browser)


if __name__ == "__main__":
    main()
