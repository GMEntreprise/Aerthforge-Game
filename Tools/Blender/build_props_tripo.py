# Blender (background): turns the user's Tripo GLB exports into game props for Unity (phase 1.4 onwards).
#
#   blender -b --factory-startup -P Tools/Blender/build_props_tripo.py -- <name> [<name> ...]
#
# For each prop listed in PROPS: imports the GLB from the user's library (never modified), joins its meshes,
# decimates to a triangle budget, scales it to its real size, puts the pivot at the middle of its base (Unity: Y up,
# Z forward), and writes into Assets/Aetherforge/Content/Props/Tripo/<Name>/:
#   <Name>.fbx                mesh only, no material (the Unity builder makes a URP Lit material),
#   <Name>_BaseColor.png      colour (sRGB),
#   <Name>_Normal.png         tangent-space normal map (OpenGL convention, as glTF),
#   <Name>_Mask.png           URP metallic map: R metallic, A smoothness (1 - glTF roughness),
#   <Name>.json               source, SHA-256, triangles before/after, real size and measures used by the builders.
# Running it again overwrites the same files: no new asset appears on a second pass.
import bpy, bmesh, sys, os, json, hashlib, math
import numpy as np
from mathutils import Vector

HOME = os.path.expanduser("~")
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "Assets/Aetherforge/Content/Props/Tripo")

# name: (manifest id, source path, real size, which dimension that size measures, triangle budget, texture size)
PROPS = {
    # Uniform scale only: at 3.4 m across, the rim stands at about 1 m, a height to lean on and drink, not to sit on.
    "Fountain": ("univers/stone-water-fountain", "Desktop/Univers_Aetherforge/GLB-3D/stone water fountain 3d model.glb", 3.4, "width", 40000, 2048),
    "Bench": ("univers/wooden-bench", "Desktop/Univers_Aetherforge/GLB-3D/wooden bench 3d model.glb", 1.9, "length", 5000, 1024),
    "Stool": ("univers/wooden-stool", "Desktop/Univers_Aetherforge/GLB-3D/wooden stool 3d model.glb", 0.46, "height", 3000, 1024),
    "Table": ("univers/wooden-table", "Desktop/Univers_Aetherforge/GLB-3D/wooden table 3d model.glb", 1.9, "length", 6000, 1024),
    "Stew": ("univers/5dce6abc-9cb2-40d8-bf14-8a4b5702e72e", "Desktop/Univers_Aetherforge/GLB-3D/5dce6abc-9cb2-40d8-bf14-8a4b5702e72e.glb", 0.22, "width", 2500, 512),
    "Mug": ("univers/ceramic-mug", "Desktop/Univers_Aetherforge/GLB-3D/ceramic mug 3d model.glb", 0.12, "height", 1200, 512),
    "Branch": ("univers/driftwood-branch", "Desktop/Univers_Aetherforge/GLB-3D/driftwood branch 3d model.glb", 1.1, "length", 2500, 512),
    "Fireplace": ("univers/stone-fireplace", "Desktop/Univers_Aetherforge/GLB-3D/stone fireplace 3d model.glb", 2.4, "height", 12000, 1024),
    # A leaf of the south gate: scaled to its height, then widened and thinned by the builder to the real passage.
    "GateLeaf": ("bureau-tripo/wooden-door-v1", "Desktop/AetherforgeAssets/Tripo/wooden door 3d model (1).glb", 3.7, "height", 8000, 1024),
    # Façade dressing of the inn (phase 1.6G prototype): its sign on a bracket and a wall lantern.
    "InnSign": ("bureau-tripo/39ec0649-8841-4b7c-a9a9-e5ae3e46839c", "Desktop/AetherforgeAssets/Tripo/39ec0649-8841-4b7c-a9a9-e5ae3e46839c.glb", 1.0, "height", 6000, 1024),
    "WallLantern": ("univers/medieval-lantern", "Desktop/Univers_Aetherforge/GLB-3D/medieval lantern 3d model.glb", 0.55, "height", 4000, 512),
    # Béthel's stable (phase 1.7B): hay rack, stone trough, saddle on its rail.
    "HayRack": ("depot-assets/tripo/c63d12bf-37d3-404f-99c4-0442464094d2", "Developer/aetherforge/AetherforgeAssets/Tripo/c63d12bf-37d3-404f-99c4-0442464094d2.glb", 1.3, "length", 5000, 1024),
    "Trough": ("depot-assets/tripo/5e320837-e86b-45dd-ad8a-ff9d04673c9d", "Developer/aetherforge/AetherforgeAssets/Tripo/5e320837-e86b-45dd-ad8a-ff9d04673c9d.glb", 1.4, "length", 5000, 1024),
    "Saddle": ("depot-assets/tripo/0d4781f7-bfa0-40f5-b56d-67825d82d454", "Developer/aetherforge/AetherforgeAssets/Tripo/0d4781f7-bfa0-40f5-b56d-67825d82d454.glb", 0.7, "length", 6000, 1024),
    "Well": ("univers/wooden-water-well", "Desktop/Univers_Aetherforge/GLB-3D/wooden water well 3d model.glb", 2.9, "height", 20000, 2048),
}


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for b in list(coll):
            coll.remove(b)


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def images_of(material):
    """Base colour, normal and metallic-roughness images of a glTF material, following the node links."""
    found = {}
    nodes = material.node_tree.nodes
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")

    def upstream_image(socket):
        stack = [socket]
        while stack:
            s = stack.pop()
            for link in s.links:
                n = link.from_node
                if n.type == "TEX_IMAGE":
                    return n.image
                stack.extend(i for i in n.inputs if i.is_linked)
        return None

    found["base"] = upstream_image(bsdf.inputs["Base Color"])
    found["normal"] = upstream_image(bsdf.inputs["Normal"])
    found["mr"] = upstream_image(bsdf.inputs["Roughness"]) or upstream_image(bsdf.inputs["Metallic"])
    return found


def save(image, path, size, convert=None):
    if image is None:
        return False
    img = image.copy()
    img.scale(size, size)
    if convert is not None:
        px = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)
        img.pixels[:] = convert(px).ravel()
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)
    return True


def to_urp_mask(px):
    # glTF: G roughness, B metallic. URP Lit metallic map: R metallic, A smoothness.
    out = np.zeros_like(px)
    out[..., 0] = px[..., 2]
    out[..., 1] = px[..., 2]
    out[..., 2] = px[..., 2]
    out[..., 3] = 1.0 - px[..., 1]
    return out


def build(name):
    ident, rel, size, measure, budget, tex = PROPS[name]
    source = os.path.join(HOME, rel)
    clear()
    bpy.ops.import_scene.gltf(filepath=source)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    # Unparent and bake every transform so that the mesh is in world space, Z up.
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    before = tris(obj)
    material = obj.data.materials[0] if obj.data.materials else None
    textures = images_of(material) if material else {}

    # Tripo splits the vertices along UV seams: weld where positions coincide (UVs are per face corner and survive),
    # otherwise the collapse cannot cross the seams and stops far above the budget.
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5 * max(obj.dimensions))
    bm.to_mesh(obj.data)
    bm.free()
    m = obj.modifiers.new("decimate", "DECIMATE")
    m.decimate_type = "COLLAPSE"
    m.ratio = min(1.0, budget / max(before, 1))
    m.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=m.name)
    after = tris(obj)

    # Real size, pivot at the middle of the base.
    co = np.array([v.co[:] for v in obj.data.vertices])
    lo, hi = co.min(0), co.max(0)
    dims = hi - lo
    reference = {"width": max(dims[0], dims[1]), "length": max(dims[0], dims[1]), "height": dims[2]}[measure]
    scale = size / reference
    centre = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]))
    for v in obj.data.vertices:
        v.co = (v.co - centre) * scale
    obj.data.update()
    co = np.array([v.co[:] for v in obj.data.vertices])
    lo, hi = co.min(0), co.max(0)

    measures = {}
    if name == "Fountain":
        # Rim: top of the outer wall, measured on the ring just inside the outer edge.
        r = np.hypot(co[:, 0], co[:, 1])
        outer = r.max()
        ring = co[(r > outer * 0.80) & (r < outer * 0.97)]
        measures["rimTop"] = float(ring[:, 2].max())
        measures["outerRadius"] = float(outer)
        # Basin floor: lowest point well inside the rim, away from the pillar.
        inner = co[(r > outer * 0.45) & (r < outer * 0.70)]
        measures["basinFloor"] = float(np.percentile(inner[:, 2], 5))
        # Inner face of the rim: smallest radius at which the rim top height is reached.
        top = co[(co[:, 2] > measures["rimTop"] - 0.03) & (co[:, 2] < measures["rimTop"] + 0.05) & (r > outer * 0.6)]
        measures["rimInnerRadius"] = float(np.hypot(top[:, 0], top[:, 1]).min())
        # Reach of the pillar above the rim, its spouts included: where the falls of water start.
        measures["pillarRadius"] = float(np.hypot(*co[co[:, 2] > measures["rimTop"] + 0.4][:, :2].T).max())
        measures["height"] = float(co[:, 2].max())
    elif name in ("Bench", "Stool", "Table"):
        # Seat or top surface: the highest dense layer of vertices.
        heights = np.sort(co[:, 2])
        measures["top"] = float(np.percentile(heights, 99.5))

    folder = os.path.join(OUT, name)
    os.makedirs(folder, exist_ok=True)
    if material:
        obj.data.materials.clear()
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    obj.name = name
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", object_types={"MESH"},
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False,
                             path_mode="STRIP", embed_textures=False)
    saved = {
        "BaseColor": save(textures.get("base"), os.path.join(folder, name + "_BaseColor.png"), tex),
        "Normal": save(textures.get("normal"), os.path.join(folder, name + "_Normal.png"), tex),
        "Mask": save(textures.get("mr"), os.path.join(folder, name + "_Mask.png"), tex, to_urp_mask),
    }
    report = {
        "manifestId": ident, "source": "~/" + rel, "sha256": sha256(source), "licence": "Tripo, REQUIRES_VERIFICATION",
        "trianglesSource": before, "triangles": after, "textureSize": tex, "textures": saved,
        "size": {"x": round(float(hi[0] - lo[0]), 3), "y": round(float(hi[2] - lo[2]), 3), "z": round(float(hi[1] - lo[1]), 3)},
        "measures": {k: round(v, 3) for k, v in measures.items()},
    }
    with open(os.path.join(folder, name + ".json"), "w") as f:
        json.dump(report, f, indent=2)
    print("PROP", name, json.dumps(report))


names = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
# Any GLB, without editing the table: -- --glb <manifest id> <absolute path> <Name> <size m> <width|length|height> <triangles> <texture px>
if names[:1] == ["--glb"]:
    ident, path, name, size, measure, budget, tex = names[1:8]
    PROPS[name] = (ident, os.path.relpath(path, HOME), float(size), measure, int(budget), int(tex))
    names = [name]
for n in names or PROPS:
    build(n)
