"""Extract the local rock-wall texture used for the dressed stone faces."""
from pathlib import Path
import tarfile

root = Path(__file__).resolve().parents[1]
package = root / "assets" / "POLY_Collection3" / "POLY-Fantasy_House__Builder.unitypackage"
out = root / "assets" / "extracted" / "FantasyStone" / "POLY-Fantasy_House__Builder"
wanted = ["Textures/Rock_Wall_Normal_AO/T_Rock_Wall_A.png"]
out.mkdir(parents=True, exist_ok=True)
if not package.exists():
    raise SystemExit("Missing fantasy house package: " + str(package))
with tarfile.open(package, "r:*") as tar:
    members = {member.name: member for member in tar.getmembers()}
    pathnames = {}
    for name, member in members.items():
        if name.endswith("pathname"):
            handle = tar.extractfile(member)
            if handle:
                pathnames[name.split("/")[0]] = handle.read().decode("utf-8", "replace").splitlines()[0].replace("\\", "/")
    found = {suffix: False for suffix in wanted}
    for guid, path in pathnames.items():
        for suffix in wanted:
            if path.endswith(suffix):
                asset = members.get(f"{guid}/asset")
                if asset is None:
                    continue
                dest = out / Path(path).name
                dest.write_bytes(tar.extractfile(asset).read())
                found[suffix] = True
                print("extracted", dest.name, dest.stat().st_size)
    missing = [suffix for suffix, ok in found.items() if not ok]
    if missing:
        raise SystemExit("Missing fantasy stone assets: " + "; ".join(missing))
print("extracted fantasy stone sources")
