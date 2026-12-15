#!/usr/bin/env python3
"""Copies selected Mixamo clips from the local library into the project and rewrites their provenance manifest.

    Tools/mixamo_import.py <ClipName> [...]       (names as in ~/Documents/AetherforgeAssets/Mixamo/animation_motion)

The library itself stays outside Assets/. Every clip in the project is listed with its Mixamo name, motion id and
SHA-256 in Content/ThirdParty/Mixamo/MANIFEST.json, under the REQUIRES_VERIFICATION rights status
(see Documentation/MIXAMO_LIBRARY.md).
"""
import csv, hashlib, json, os, shutil, sys

LIBRARY = os.path.expanduser("~/Documents/AetherforgeAssets/Mixamo")
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets/Aetherforge/Content/ThirdParty/Mixamo")
CLIPS = os.path.join(ROOT, "Animations")


def main(names):
    os.makedirs(CLIPS, exist_ok=True)
    for name in names:
        source = os.path.join(LIBRARY, "animation_motion", name + ".fbx")
        if not os.path.isfile(source):
            raise SystemExit("Not in the local library: " + name)
        shutil.copyfile(source, os.path.join(CLIPS, name + ".fbx"))
    meta = {r["file"].split("/")[1][:-4]: r for r in csv.DictReader(open(os.path.join(LIBRARY, "metadata.csv")))}
    clips = {}
    for f in sorted(os.listdir(CLIPS)):
        if not f.endswith(".fbx"):
            continue
        n = f[:-4]
        m = meta[n]
        clips[n] = {"file": f, "mixamo_name": m["prompt"], "description": m["description"], "frames": int(m["frames"]),
                    "motion_id": m["motion_id"], "sha256": hashlib.sha256(open(os.path.join(CLIPS, f), "rb").read()).hexdigest()}
    manifest = {
        "source": "Adobe Mixamo library, through the community mirror https://huggingface.co/datasets/Ayamkeren/Mixamo-Animations-Characters (folder animation_motion/)",
        "rights": "Adobe Mixamo terms (https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html): royalty-free use in games for the holder of an Adobe ID. The community mirror's own redistribution is not covered by those terms.",
        "status": "REQUIRES_VERIFICATION",
        "before_release": "Re-download each clip below by its Mixamo name from the studio's own Mixamo account (same motion_id), replace the file at the same path, and change this status to AUTHORISED. Never publish these FBX files in a public repository.",
        "clips": clips,
    }
    open(os.path.join(ROOT, "MANIFEST.json"), "w").write(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n")
    print(len(clips), "clips listed")


if __name__ == "__main__":
    main(sys.argv[1:])
