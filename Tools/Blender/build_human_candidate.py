# Phase 2.8.2 character lab: one realistic human candidate made with MPFB2 (MakeHuman for Blender).
#   BLENDER_USER_RESOURCES=<profile with the MPFB extension and the makehuman_system_assets pack> \
#   blender -b --python Tools/Blender/build_human_candidate.py -- <output folder>
#
# MPFB's code is GPLv3 and only runs inside Blender; the assets it assembles (base mesh, targets, skins, eyes,
# eyebrows, hair, rigs) are CC0 1.0, and the MakeHuman team claims nothing over exported characters
# (LICENSE.md, section D). Writes Candidate.fbx and a portrait render for review.
import importlib, math, os, sys
import bpy
from mathutils import Vector

OUT = sys.argv[-1]
# Clothing (MakeHuman community packs, CC0): AETHERFORGE_OUTFIT="clothes/<item>.mhclo,..." or the apprentice's default.
OUTFIT = [c for c in os.environ.get("AETHERFORGE_OUTFIT", "toigo_fisherman_sweater,toigo_wool_pants,culturalibre_hero_boots_2").split(",") if c]


def mpfb(module, symbol):
    for name in list(sys.modules):
        if name.endswith(module):
            return getattr(importlib.import_module(name), symbol)
    raise ValueError(module)


HumanService = mpfb("mpfb.services.humanservice", "HumanService")
AssetService = mpfb("mpfb.services.assetservice", "AssetService")
ExportService = mpfb("mpfb.services.exportservice", "ExportService")
ObjectService = mpfb("mpfb.services.objectservice", "ObjectService")
TargetService = mpfb("mpfb.services.targetservice", "TargetService")


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    macros = TargetService.get_default_macro_info_dict()
    # A young adult man of slim, working build: Aubin's age and silhouette, not a bodybuilder.
    macros.update({"gender": 1.0, "age": 0.43, "muscle": 0.56, "weight": 0.46, "height": 0.55, "proportions": 0.65})
    macros["race"] = {"asian": 0.05, "caucasian": 0.85, "african": 0.10}
    human = HumanService.create_human(macro_detail_dict=macros)
    skin = AssetService.find_asset_absolute_path("young_caucasian_male.mhmat", asset_subdir="skins")
    HumanService.set_character_skin(skin, human, skin_type="GAMEENGINE")
    HumanService.add_builtin_rig(human, "game_engine")
    for subdir, name, kind in (("eyes", "low-poly.mhclo", "Eyes"), ("eyebrows", "eyebrow001.mhclo", "Eyebrows"),
                               ("eyelashes", "eyelashes01.mhclo", "Eyelashes"), ("teeth", "teeth_base.mhclo", "Teeth"),
                               ("tongue", "tongue01.mhclo", "Tongue"), ("hair", "short02.mhclo", "Hair")):
        path = AssetService.find_asset_absolute_path(name, asset_subdir=subdir)
        if path is None:
            raise RuntimeError("Missing MakeHuman asset " + subdir + "/" + name)
        HumanService.add_mhclo_asset(path, human, asset_type=kind, material_type="GAMEENGINE")
    for item in OUTFIT:
        path = AssetService.find_asset_absolute_path(item + ".mhclo", asset_subdir="clothes")
        if path is None:
            raise RuntimeError("Missing clothing " + item)
        HumanService.add_mhclo_asset(path, human, asset_type="Clothes", material_type="GAMEENGINE")
    return human


def belt(human):
    """A leather belt over the hem of the tunic: it hides where tunic and trousers meet, as a real belt does.
    Its ring follows the widest of the two garments at that height, 1.2 cm proud, 5.5 cm tall, skinned to the hips."""
    import bmesh
    from mathutils import Vector
    def garment(word):
        return next((o for o in bpy.data.objects if o.type == "MESH" and word in o.name.lower() and not o.name.endswith("_export")), None)
    top_layer = garment("sweater") or garment("shirt")
    pants = garment("pants")
    if top_layer is None or pants is None:
        return
    depsgraph = bpy.context.evaluated_depsgraph_get()
    def points(o):
        m = o.evaluated_get(depsgraph).to_mesh()
        result = [o.matrix_world @ v.co for v in m.vertices]
        o.evaluated_get(depsgraph).to_mesh_clear()
        return result
    shirt = points(top_layer)
    hip_band = [p for p in shirt if p.z < min(q.z for q in shirt) + 0.04]
    hem = sum(p.z for p in hip_band) / len(hip_band)
    centre = sum(hip_band, Vector()) / len(hip_band)
    band = [p for p in shirt + points(pants) if abs(p.z - hem) < 0.04]
    sectors = 48
    radius = {}
    for p in band:
        a = round(math.atan2(p.y - centre.y, p.x - centre.x) / (math.tau / sectors)) % sectors
        radius[a] = max(radius.get(a, 0.0), math.hypot(p.x - centre.x, p.y - centre.y))
    mean = sum(radius.values()) / len(radius)
    # The trousers' waistband goes under the tunic: pull it in where it would show through the hem.
    for v in pants.data.vertices:
        world = pants.matrix_world @ v.co
        if world.z > hem - 0.045:
            inward = Vector((centre.x - world.x, centre.y - world.y, 0.0))
            if inward.length > 1e-4:
                world += inward.normalized() * min(0.018, inward.length * 0.12)
                v.co = pants.matrix_world.inverted() @ world
    bm = bmesh.new()
    rows = []
    for z in (hem - 0.035, hem + 0.02):
        row = []
        for i in range(sectors):
            a = i * math.tau / sectors
            r = max(radius.get(i, mean), mean * 0.85) + 0.012
            row.append(bm.verts.new((centre.x + math.cos(a) * r, centre.y + math.sin(a) * r, z)))
        rows.append(row)
    for i in range(sectors):
        bm.faces.new((rows[0][i], rows[0][(i + 1) % sectors], rows[1][(i + 1) % sectors], rows[1][i]))
    data = bpy.data.meshes.new("Belt")
    bm.to_mesh(data)
    data.materials.append(bpy.data.materials.new("Human.belt"))
    obj = bpy.data.objects.new("Human.belt", data)
    bpy.context.scene.collection.objects.link(obj)
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    obj.parent = rig
    for bone, weight in (("pelvis", 0.75), ("spine_01", 0.25)):
        obj.vertex_groups.new(name=bone).add([v.index for v in data.vertices], weight, "REPLACE")
    obj.modifiers.new("Armature", "ARMATURE").object = rig


def export(human):
    root = ExportService.create_character_copy(human, name_suffix="_export")

    mesh = ObjectService.find_object_of_type_amongst_nearest_relatives(root, "Basemesh")
    ExportService.bake_modifiers_remove_helpers(mesh, bake_masks=True, bake_subdiv=False, remove_helpers=True, also_proxy=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in [root] + list(root.children_recursive):
        o.select_set(True)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Candidate.fbx"), use_selection=True, add_leaf_bones=False,
                             path_mode="COPY", embed_textures=False, mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_ALL")
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in root.children_recursive if o.type == "MESH")
    print("CANDIDATE", len(root.data.bones), "bones", tris, "triangles", [o.name for o in root.children_recursive if o.type == "MESH"])
    for o in [root] + list(root.children_recursive):
        o.hide_render = True


def preview_colours():
    """Flat stand-in colours for the review render only: linen blue tunic, brown wool, dark leather."""
    for o in bpy.data.objects:
        if o.type != "MESH" or not o.data.materials:
            continue
        name = o.name.lower()
        colour = (0.10, 0.16, 0.32) if "sweater" in name or "shirt" in name else (0.25, 0.18, 0.12) if "pants" in name else (0.12, 0.08, 0.06) if "boot" in name or "glove" in name or "belt" in name else None
        if colour is None:
            continue
        for m in o.data.materials:
            if m is not None and not m.use_nodes:
                m.use_nodes = True
            bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None) if m else None
            if bsdf:
                for link in list(bsdf.inputs["Base Color"].links):
                    m.node_tree.links.remove(link)
                bsdf.inputs["Base Color"].default_value = (*colour, 1)
                bsdf.inputs["Roughness"].default_value = 0.85


def portrait(human):
    preview_colours()
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in {e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items} else "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 1200, 900
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    cam.data.lens = 85
    head = Vector((0, 0, 1.62))
    cam.location = head + Vector((0.55, -1.55, 0.05))
    cam.rotation_euler = (head - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    for name, energy, rot in (("key", 4.0, (math.radians(55), 0, math.radians(35))), ("fill", 1.2, (math.radians(70), 0, math.radians(-120)))):
        light = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN"))
        light.data.energy = energy
        light.rotation_euler = rot
        scene.collection.objects.link(light)
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.42, 0.46, 0.52, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    scene.world = world
    scene.render.filepath = os.path.join(OUT, "candidate_portrait.png")
    bpy.ops.render.render(write_still=True)
    cam.location = Vector((0, -4.2, 1.0))
    cam.data.lens = 50
    cam.rotation_euler = (Vector((0, 0, 0.95)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(OUT, "candidate_full.png")
    bpy.ops.render.render(write_still=True)


human = build()
belt(human)
export(human)
portrait(human)
