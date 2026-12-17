#!/usr/bin/env python3
"""Inventory of the user's 3D sources (GLB, glTF, FBX, ZIP), read only.

Each source file is one entry, even when two files share a name (Tripo reuses names) or a content:
- id: stable, derived from the source root and the relative path, never from the content;
- sha256: fingerprint of the bytes, to spot revisions and identical copies;
- for GLB: triangles, size in metres (from the POSITION bounds and node transforms), skin, animations, textures.
Status, category and usage come from Documentation/Assets/glb_decisions.csv (kept by hand) and are merged in.

Usage: python3 -I Tools/Assets/glb_manifest.py  (writes Documentation/Assets/MANIFESTE_3D.csv)
"""
import csv, hashlib, json, math, os, re, struct, sys

HOME = os.path.expanduser("~")
ROOTS = [
    ("univers", os.path.join(HOME, "Desktop/Univers_Aetherforge/GLB-3D")),
    ("bureau-tripo", os.path.join(HOME, "Desktop/AetherforgeAssets/Tripo")),
    ("bureau-characters", os.path.join(HOME, "Desktop/AetherforgeAssets/Characters")),
    ("materiaux", os.path.join(HOME, "Desktop/Materieaux-GLB")),
    ("depot-assets", os.path.join(HOME, "Developer/aetherforge/AetherforgeAssets")),
]
EXT = (".glb", ".gltf", ".fbx", ".zip")
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "Documentation/Assets/MANIFESTE_3D.csv")
DECISIONS = os.path.join(REPO, "Documentation/Assets/glb_decisions.csv")


def slug(text):
    text = text.lower().replace(" 3d model", "")
    text = re.sub(r"\((\d+)\)", r"v\1", text)
    return re.sub(r"[^a-z0-9]+", "-", text).strip("-")


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def mat_mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def node_matrix(n):
    if "matrix" in n:
        m = n["matrix"]
        return [[m[c * 4 + r] for c in range(4)] for r in range(4)]
    tx, ty, tz = n.get("translation", [0, 0, 0])
    x, y, z, w = n.get("rotation", [0, 0, 0, 1])
    sx, sy, sz = n.get("scale", [1, 1, 1])
    r = [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
         [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
         [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]
    return [[r[0][0] * sx, r[0][1] * sy, r[0][2] * sz, tx], [r[1][0] * sx, r[1][1] * sy, r[1][2] * sz, ty],
            [r[2][0] * sx, r[2][1] * sy, r[2][2] * sz, tz], [0, 0, 0, 1]]


def glb_info(path):
    with open(path, "rb") as f:
        magic, version, length = struct.unpack("<III", f.read(12))
        if magic != 0x46546C67:
            return {"error": "pas un GLB"}
        size, kind = struct.unpack("<II", f.read(8))
        doc = json.loads(f.read(size))
    acc = doc.get("accessors", [])
    meshes = doc.get("meshes", [])
    tris = []
    for m in meshes:
        t = 0
        for p in m.get("primitives", []):
            if p.get("mode", 4) != 4:
                continue
            if "indices" in p:
                t += acc[p["indices"]]["count"] // 3
            else:
                t += acc[p["attributes"]["POSITION"]]["count"] // 3
        tris.append(t)
    lo, hi = [math.inf] * 3, [-math.inf] * 3
    total = 0
    nodes = doc.get("nodes", [])
    scenes = doc.get("scenes", [{"nodes": list(range(len(nodes)))}])
    stack = [(i, [[1, 0, 0, 0], [0, 1, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]]) for i in scenes[doc.get("scene", 0)].get("nodes", [])]
    while stack:
        i, parent = stack.pop()
        n = nodes[i]
        m = mat_mul(parent, node_matrix(n))
        if "mesh" in n:
            total += tris[n["mesh"]]
            for p in meshes[n["mesh"]].get("primitives", []):
                a = acc[p["attributes"]["POSITION"]]
                if "min" not in a:
                    continue
                for cx in (a["min"][0], a["max"][0]):
                    for cy in (a["min"][1], a["max"][1]):
                        for cz in (a["min"][2], a["max"][2]):
                            v = [m[r][0] * cx + m[r][1] * cy + m[r][2] * cz + m[r][3] for r in range(3)]
                            lo = [min(lo[k], v[k]) for k in range(3)]
                            hi = [max(hi[k], v[k]) for k in range(3)]
        for c in n.get("children", []):
            stack.append((c, m))
    dims = [hi[k] - lo[k] for k in range(3)] if lo[0] != math.inf else [0, 0, 0]
    images = doc.get("images", [])
    return {
        "triangles": total,
        # glTF is Y-up: width X, height Y, depth Z, in metres.
        "dims": "%.2f x %.2f x %.2f" % (dims[0], dims[1], dims[2]),
        "skins": len(doc.get("skins", [])),
        "animations": len(doc.get("animations", [])),
        "textures": len(images),
        "generator": doc.get("asset", {}).get("generator", ""),
    }


def load_decisions():
    if not os.path.exists(DECISIONS):
        return {}
    with open(DECISIONS, newline="", encoding="utf-8") as f:
        return {row["id"]: row for row in csv.DictReader(f)}


def default_decision(ident, ext):
    """Entries that are not Tripo GLB exports: CC0 packs, PolyHaven, character archives."""
    if "/quaternius/farm-animal/" in ident or "/quaternius/animaux-sauvages/" in ident:
        return {"categorie": "animal", "contenu_vu": "animal low poly Quaternius avec squelette et animations (CC0)", "statut": "CATALOGUE",
                "usage_ou_blocage": "Animal animé CC0 : candidat pour les animaux vivants (voir 1.7)."}
    if "/polyhaven/" in ident:
        return {"categorie": "mobilier", "contenu_vu": "mobilier Poly Haven CC0 (glTF, textures 1K)", "statut": "CATALOGUE", "usage_ou_blocage": "Disponible, non importé."}
    if "/quaternius/" in ident:
        return {"categorie": "cc0", "contenu_vu": "modèle low poly Quaternius (CC0)", "statut": "CATALOGUE", "usage_ou_blocage": "Disponible, non importé."}
    if ext == "zip":
        return {"categorie": "personnage", "contenu_vu": "archive de personnage Tripo", "statut": "NON_OUVERT",
                "usage_ou_blocage": "Archive de personnage : domaine de l'agent principal, non ouverte ici."}
    return {"statut": "INVENTORIE"}


def main():
    decisions = load_decisions()
    rows, ids, by_hash = [], set(), {}
    for label, root in ROOTS:
        if not os.path.isdir(root):
            print("absent:", root, file=sys.stderr)
            continue
        for dirpath, dirs, files in os.walk(root):
            dirs.sort()
            for name in sorted(files):
                if not name.lower().endswith(EXT):
                    continue
                path = os.path.join(dirpath, name)
                rel = os.path.relpath(path, root)
                ident = label + "/" + "/".join(slug(part) for part in os.path.splitext(rel)[0].split(os.sep))
                ext = os.path.splitext(name)[1].lower().lstrip(".")
                if ident in ids:
                    ident += "-" + ext
                assert ident not in ids, ident
                ids.add(ident)
                digest = sha256(path)
                info = glb_info(path) if ext == "glb" else {}
                twin = by_hash.setdefault(digest, ident)
                d = decisions.get(ident) or dict(decisions.get(twin, {}))
                if not d:
                    d = default_decision(ident, ext)
                elif ident not in decisions:
                    d["usage_ou_blocage"] = "Copie identique de " + twin + ". " + d.get("usage_ou_blocage", "")
                    d["statut"] = "COPIE" if d.get("statut") != "UTILISE" else "COPIE_DE_SOURCE_UTILISEE"
                rows.append({
                    "id": ident, "chemin": path.replace(HOME, "~"), "format": ext, "octets": os.path.getsize(path),
                    "sha256": digest, "meme_contenu_que": "" if twin == ident else twin,
                    "triangles": info.get("triangles", ""), "dimensions_m_XYZ": info.get("dims", ""),
                    "squelette": info.get("skins", ""), "animations": info.get("animations", ""),
                    "textures": info.get("textures", ""), "erreur": info.get("error", ""),
                    "categorie": d.get("categorie", ""), "contenu_vu": d.get("contenu_vu", ""),
                    "statut": d.get("statut", "INVENTORIE"), "usage_ou_blocage": d.get("usage_ou_blocage", ""),
                    "destination": d.get("destination", ""),
                })
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=list(rows[0].keys()))
        w.writeheader()
        w.writerows(rows)
    print(len(rows), "entrées,", len({r['sha256'] for r in rows}), "contenus distincts ->", OUT)


if __name__ == "__main__":
    main()
