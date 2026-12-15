#!/usr/bin/env python3
"""Downloads CC0 scans from Poly Haven and ambientCG into the project and records where each file came from.

    Tools/fetch_cc0.py texture <polyhaven id> [...] [--res 2k]
    Tools/fetch_cc0.py hdri <polyhaven id> [--res 2k]
    Tools/fetch_cc0.py ambientcg <ambientCG id> [...]      (2K JPG; needs ImageMagick to pack the ARM map)
    Tools/fetch_cc0.py maps <polyhaven model id> <map> [...] [--res 2k]   (texture maps of a model, e.g. twig_diff)

Textures arrive as three maps that match the Aetherforge surface shaders:
    <id>_diff.jpg  albedo (sRGB)
    <id>_nor.png   OpenGL normal map (Unity convention)
    <id>_arm.jpg   R occlusion, G roughness, B metallic (linear)
Every downloaded file is listed with its URL and checksum in Content/ThirdParty/PolyHaven/MANIFEST.json
(ambientCG scans in Content/ThirdParty/AmbientCG/MANIFEST.json).
Poly Haven and ambientCG assets are CC0 1.0: commercial use allowed, attribution not required.
"""
import hashlib
import io
import json
import subprocess
import sys
import tempfile
import urllib.request
import zipfile
from pathlib import Path

THIRD_PARTY = Path(__file__).resolve().parent.parent / "Assets/Aetherforge/Content/ThirdParty"
ROOT = THIRD_PARTY / "PolyHaven"
MANIFEST = ROOT / "MANIFEST.json"
AMBIENT = THIRD_PARTY / "AmbientCG"
AMBIENT_API = "https://ambientcg.com/api/v2/full_json"
API = "https://api.polyhaven.com"
AGENT = {"User-Agent": "aetherforge-asset-fetch/1.0"}

TEXTURE_MAPS = [("Diffuse", "jpg", "diff"), ("nor_gl", "png", "nor"), ("arm", "jpg", "arm")]


def get_json(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT)) as r:
        return json.load(r)


def download(url, target, md5):
    target.parent.mkdir(parents=True, exist_ok=True)
    if target.exists() and hashlib.md5(target.read_bytes()).hexdigest() == md5:
        return False
    with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT)) as r:
        data = r.read()
    if hashlib.md5(data).hexdigest() != md5:
        raise SystemExit("Checksum mismatch for " + url)
    target.write_bytes(data)
    return True


def load_manifest():
    if MANIFEST.exists():
        return json.loads(MANIFEST.read_text())
    return {"source": "https://polyhaven.com", "license": "CC0 1.0", "assets": {}}


def fetch_texture(asset, res, manifest):
    info = get_json(f"{API}/info/{asset}")
    files = get_json(f"{API}/files/{asset}")
    record = {"type": "texture", "name": info.get("name", asset), "resolution": res, "page": f"https://polyhaven.com/a/{asset}", "files": {}}
    for key, ext, suffix in TEXTURE_MAPS:
        entry = files[key][res][ext]
        target = ROOT / "Textures" / asset / f"{asset}_{suffix}.{ext}"
        changed = download(entry["url"], target, entry["md5"])
        record["files"][target.name] = {"url": entry["url"], "md5": entry["md5"]}
        print(("downloaded " if changed else "up to date ") + str(target.relative_to(ROOT)))
    manifest["assets"][asset] = record


def fetch_hdri(asset, res, manifest):
    info = get_json(f"{API}/info/{asset}")
    files = get_json(f"{API}/files/{asset}")
    entry = files["hdri"][res]["exr"]
    target = ROOT / "HDRI" / f"{asset}_{res}.exr"
    changed = download(entry["url"], target, entry["md5"])
    manifest["assets"][asset] = {"type": "hdri", "name": info.get("name", asset), "resolution": res,
                                 "page": f"https://polyhaven.com/a/{asset}", "files": {target.name: {"url": entry["url"], "md5": entry["md5"]}}}
    print(("downloaded " if changed else "up to date ") + str(target.relative_to(ROOT)))


def fetch_ambientcg(asset):
    """One ambientCG material: albedo, OpenGL normal, and occlusion/roughness/metalness packed into one map."""
    query = f"{AMBIENT_API}?id={asset}&include=downloadData"
    found = get_json(query)["foundAssets"]
    if not found:
        raise SystemExit("No ambientCG asset " + asset)
    downloads = found[0]["downloadFolders"]["default"]["downloadFiletypeCategories"]["zip"]["downloads"]
    entry = next(d for d in downloads if d["attribute"] == "2K-JPG")
    with urllib.request.urlopen(urllib.request.Request(entry["fullDownloadPath"], headers=AGENT)) as r:
        data = r.read()
    digest = hashlib.sha256(data).hexdigest()
    folder = AMBIENT / "Textures" / asset
    folder.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp, zipfile.ZipFile(io.BytesIO(data)) as archive:
        names = archive.namelist()

        def pick(kind):
            match = [n for n in names if n.endswith(f"_{kind}.jpg")]
            return archive.extract(match[0], tmp) if match else None

        colour, normal = pick("Color"), pick("NormalGL")
        ao, rough, metal = pick("AmbientOcclusion"), pick("Roughness"), pick("Metalness")
        if not (colour and normal and rough):
            raise SystemExit(asset + " lacks a colour, normal or roughness map: " + ", ".join(names))
        Path(folder / f"{asset}_diff.jpg").write_bytes(Path(colour).read_bytes())
        subprocess.run(["magick", normal, str(folder / f"{asset}_nor.png")], check=True)
        black = ["-size", "2048x2048", "xc:black"]
        white = ["-size", "2048x2048", "xc:white"]
        r_channel = [ao] if ao else white
        b_channel = [metal] if metal else black
        subprocess.run(["magick", *r_channel, rough, *b_channel, "-resize", "2048x2048!", "-colorspace", "gray",
                        "-combine", "-set", "colorspace", "sRGB", "-quality", "92", str(folder / f"{asset}_arm.jpg")], check=True)
    manifest_path = AMBIENT / "MANIFEST.json"
    manifest = json.loads(manifest_path.read_text()) if manifest_path.exists() else {"source": "https://ambientcg.com", "license": "CC0 1.0", "assets": {}}
    manifest["assets"][asset] = {"type": "texture", "resolution": "2K-JPG", "page": f"https://ambientcg.com/view?id={asset}",
                                 "archive": {"url": entry["fullDownloadPath"], "sha256": digest},
                                 "packed": "arm = AmbientOcclusion (R, white if absent), Roughness (G), Metalness (B, black if absent)"}
    manifest_path.write_text(json.dumps(manifest, indent=2, sort_keys=True) + "\n")
    print("downloaded " + asset)


def fetch_model_maps(asset, maps, res, manifest):
    """Some texture maps of a Poly Haven model (leaf and twig atlases), without its film-resolution mesh."""
    files = get_json(f"{API}/files/{asset}")
    record = manifest["assets"].setdefault(asset, {"type": "model maps", "resolution": res, "page": f"https://polyhaven.com/a/{asset}", "files": {}})
    for key in maps:
        formats = files[key][res]
        ext = "png" if ("alpha" in key.lower() or "nor" in key or "png" in formats and "jpg" not in formats) else "jpg"
        entry = formats[ext]
        target = ROOT / "Models" / asset / f"{asset}_{key.lower()}.{ext}"
        changed = download(entry["url"], target, entry["md5"])
        record["files"][target.name] = {"url": entry["url"], "md5": entry["md5"]}
        print(("downloaded " if changed else "up to date ") + str(target.relative_to(ROOT)))


def main(argv):
    if len(argv) >= 3 and argv[0] == "maps":
        res = "2k"
        if "--res" in argv:
            i = argv.index("--res")
            res = argv[i + 1]
            argv = argv[:i] + argv[i + 2:]
        manifest = load_manifest()
        fetch_model_maps(argv[1], argv[2:], res, manifest)
        MANIFEST.write_text(json.dumps(manifest, indent=2, sort_keys=True) + "\n")
        return
    if len(argv) >= 2 and argv[0] == "ambientcg":
        for asset in argv[1:]:
            fetch_ambientcg(asset)
        return
    if len(argv) < 2 or argv[0] not in ("texture", "hdri"):
        raise SystemExit(__doc__)
    res = "2k"
    if "--res" in argv:
        i = argv.index("--res")
        res = argv[i + 1]
        argv = argv[:i] + argv[i + 2:]
    kind, ids = argv[0], argv[1:]
    manifest = load_manifest()
    for asset in ids:
        (fetch_texture if kind == "texture" else fetch_hdri)(asset, res, manifest)
    ROOT.mkdir(parents=True, exist_ok=True)
    MANIFEST.write_text(json.dumps(manifest, indent=2, sort_keys=True) + "\n")


if __name__ == "__main__":
    main(sys.argv[1:])
