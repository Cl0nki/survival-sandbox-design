"""List pathnames inside Unity packages without extracting assets."""
from pathlib import Path
import sys
import tarfile

root = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
packages = sorted(root.glob("*.unitypackage")) if root.is_dir() else [root]
needles = tuple(arg.lower() for arg in sys.argv[2:])

for package in packages:
    print("PACKAGE", package.name, package.stat().st_size)
    counts = {"fbx": 0, "prefab": 0, "png": 0, "mat": 0, "shader": 0, "other": 0}
    shown = 0
    with tarfile.open(package, "r:*") as tar:
        names = {}
        for member in tar:
            if member.name.endswith("pathname") or member.name.endswith("/pathname"):
                handle = tar.extractfile(member)
                if handle:
                    key = member.name.split("/")[0]
                    names[key] = handle.read().decode("utf-8", "replace").strip().splitlines()[0]
        for path in sorted(set(names.values())):
            lower = path.lower()
            if lower.endswith(".fbx"):
                counts["fbx"] += 1
            elif lower.endswith(".prefab"):
                counts["prefab"] += 1
            elif lower.endswith((".png", ".tga", ".jpg", ".jpeg")):
                counts["png"] += 1
            elif lower.endswith(".mat"):
                counts["mat"] += 1
            elif lower.endswith((".shader", ".shadergraph")):
                counts["shader"] += 1
            else:
                counts["other"] += 1
            if needles and not any(n in lower for n in needles):
                continue
            if shown < 100:
                print(" ", path)
                shown += 1
    print(" COUNTS", counts, "listed", shown)
