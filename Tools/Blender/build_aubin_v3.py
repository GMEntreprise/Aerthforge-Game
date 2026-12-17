# Blender (background): Aubin V3, the user's own rigged and animated Tripo export (Aubin (1).zip, 17/12/2026).
#
#   blender -b --factory-startup -P Tools/Blender/build_aubin_v3.py -- <extracted folder with the .fbx and its .fbm>
#
# The source is never modified. It holds one mesh (25.7 k faces) skinned to a 67-bone humanoid armature
# (Hips, Spine, Chest, UpperChest, Left_UpperArm…) and 28 clips. It is stored at 0.98 m: exported at a 1.84 m bind pose, with
# its clips (their translations scale with it), standing 1.83 m tall, into Assets/Aetherforge/Content/Characters/Aubin/AubinTripo.fbx, the
# path the game already uses, and its maps into Textures/AubinTripo_{BaseColor,Normal,ORM}.png at 2048 px.
import bpy, sys, os, glob
import numpy as np

# Measured in Unity with his rest clip (Breathing_Idle): exported at a 1.70 m bind pose he stood 1.66 m in the game
# (RealisticPlayerTests). 1.84 m of bind height gives the about 1.80 m standing height of the character sheet.
HEIGHT = 1.84
REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "Assets/Aetherforge/Content/Characters/Aubin")
source_dir = sys.argv[sys.argv.index("--") + 1]
fbx = glob.glob(os.path.join(source_dir, "*.fbx"))[0]
fbm = glob.glob(os.path.join(source_dir, "*.fbm"))[0]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
mesh = next(o for o in bpy.data.objects if o.type == "MESH")
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
co = np.array([(mesh.matrix_world @ v.co)[:] for v in mesh.data.vertices])
height = float(co[:, 2].max() - co[:, 2].min())
scale = HEIGHT / height
print("AUBIN source height", round(height, 3), "m, scale", round(scale, 4), "clips", len(bpy.data.actions))

# Every clip stays: the importer picks those the game uses. Clips are kept as actions, not left on the armature.
arm.animation_data_create()
arm.animation_data.action = None
for o in bpy.data.objects:
    o.select_set(o in (mesh, arm))
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "AubinTripo.fbx"), use_selection=True, global_scale=scale,
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                         object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, use_armature_deform_only=False,
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
                         bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.5,
                         mesh_smooth_type="FACE", path_mode="STRIP", embed_textures=False)


def load(name):
    return bpy.data.images.load(os.path.join(fbm, name))


def save(image, path, convert=None, size=2048):
    image.scale(size, size)
    if convert is not None:
        px = np.array(image.pixels[:], dtype=np.float32).reshape(size, size, 4)
        image.pixels[:] = convert(px).ravel()
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()


textures = os.path.join(OUT, "Textures")
save(load("Aubin_basecolor.png"), os.path.join(textures, "AubinTripo_BaseColor.png"))
save(load("Aubin_normal.png"), os.path.join(textures, "AubinTripo_Normal.png"))
rough = load("Aubin_roughness.png")
rough.scale(2048, 2048)
r = np.array(rough.pixels[:], dtype=np.float32).reshape(2048, 2048, 4)
metal = load("Aubin_metallic.png")
metal.scale(2048, 2048)
m = np.array(metal.pixels[:], dtype=np.float32).reshape(2048, 2048, 4)
# The character shader's ORM: R occlusion (none baked: white), G roughness, B metallic.
orm = bpy.data.images.new("orm", 2048, 2048, alpha=True)
px = np.ones((2048, 2048, 4), dtype=np.float32)
px[..., 1] = r[..., 0]
px[..., 2] = m[..., 0]
orm.pixels[:] = px.ravel()
orm.filepath_raw = os.path.join(textures, "AubinTripo_ORM.png")
orm.file_format = "PNG"
orm.save()
print("AUBIN written", os.path.join(OUT, "AubinTripo.fbx"))
