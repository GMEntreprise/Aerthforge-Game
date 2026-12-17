# Blender (background): one of the user's rigged Tripo characters (67-bone humanoid like Aubin V3) made ready for the
# game. The source folder (an extracted zip of ~/Desktop/animation) is never modified.
#
#   blender -b --factory-startup -P Tools/Blender/build_tripo_character.py -- <extracted folder> <Name> <bind height m>
#
# Writes Assets/Aetherforge/Content/Characters/Tripo/<Name>/<Name>.fbx (mesh, armature, its own clips, scaled so that
# the bind pose measures the given height) and <Name>_BaseColor / _Normal / _ORM.png at 2048 px at most
# (ORM: R occlusion = 1, G roughness, B metallic, the layout of the game's character shader).
import bpy, sys, os, glob
import numpy as np

args = sys.argv[sys.argv.index("--") + 1:]
source, name, height = args[0], args[1], float(args[2])
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "Assets/Aetherforge/Content/Characters/Tripo", name)
os.makedirs(OUT, exist_ok=True)
fbx = glob.glob(os.path.join(source, "**", "*.fbx"), recursive=True)[0]
pngs = glob.glob(os.path.join(source, "**", "*.png"), recursive=True)


def find(*keys):
    for key in keys:
        for p in pngs:
            if key in os.path.basename(p).lower():
                return p
    return None


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
mesh = next(o for o in bpy.data.objects if o.type == "MESH")
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
co = np.array([(mesh.matrix_world @ v.co)[:] for v in mesh.data.vertices])
scale = height / float(co[:, 2].max() - co[:, 2].min())
arm.animation_data_create()
arm.animation_data.action = None
# The last clip read leaves its pose on the bones: back to the rest pose, or the exported mesh is bound in that pose
# (the blacksmith came out crouched as in his "dig", the elder with an arm out as in his wave).
for bone in arm.pose.bones:
    bone.matrix_basis.identity()
bpy.context.view_layer.update()
for o in bpy.data.objects:
    o.select_set(o in (mesh, arm))
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, global_scale=scale,
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                         object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=bool(bpy.data.actions),
                         bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                         bake_anim_simplify_factor=0.5, mesh_smooth_type="FACE", path_mode="STRIP", embed_textures=False, use_mesh_modifiers=False)


def load(path, size=2048):
    image = bpy.data.images.load(path)
    w = min(size, image.size[0])
    image.scale(w, w)
    return image, w


def save(path, target):
    if path is None:
        return False
    image, _ = load(path)
    image.filepath_raw = target
    image.file_format = "PNG"
    image.save()
    return True


save(find("basecolor", "base_color"), os.path.join(OUT, name + "_BaseColor.png"))
save(find("normal"), os.path.join(OUT, name + "_Normal.png"))
rough, metal = find("roughness"), find("metallic")
if rough:
    r, w = load(rough)
    px = np.ones((w, w, 4), dtype=np.float32)
    px[..., 1] = np.array(r.pixels[:], dtype=np.float32).reshape(w, w, 4)[..., 0]
    if metal:
        m, mw = load(metal, w)
        px[..., 2] = np.array(m.pixels[:], dtype=np.float32).reshape(mw, mw, 4)[..., 0]
    else:
        px[..., 2] = 0.0
    orm = bpy.data.images.new("orm", w, w, alpha=True)
    orm.pixels[:] = px.ravel()
    orm.filepath_raw = os.path.join(OUT, name + "_ORM.png")
    orm.file_format = "PNG"
    orm.save()
print("CHARACTER", name, "scale", round(scale, 4), "clips", [a.name for a in bpy.data.actions])
