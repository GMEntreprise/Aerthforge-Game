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
    return human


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


def portrait(human):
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
export(human)
portrait(human)
