# Aubin from Tripo (phase 2.8.3C): turns the studio's Tripo generation (one fused 5-million-triangle mesh, no skeleton,
# 8K textures) into a game character on Aubin V2's skeleton.
#   blender -b --python Tools/Blender/build_aubin_tripo.py -- <tripo.glb> <Aubin.fbx (MPFB V2, for its rig)> <output folder>
#
# 1. Scale to 1.83 m and turn to face like the MPFB body (Tripo faces +X, MPFB -Y).
# 2. Low-poly: weld, decimate to TARGET triangles, fresh UVs. Collapsing the source directly smeared its atlas of
#    thousands of tiny UV islands (white speckles), so the textures are baked instead, from the 5M source:
#    base colour, tangent normal (geometry + source normal map), roughness, metal, and occlusion, packed for Unity.
# 3. Skin: V2's armature is posed onto the Tripo body (arms and legs aligned on the hands and feet), the V2 meshes
#    in that pose lend their weights to the nearest surface, then the pose becomes the rest pose.
# Writes AubinTripo.fbx and AubinTripo_BaseColor.png, _Normal.png, _ORM.png, plus review renders.
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

SOURCE, RIG, OUT = sys.argv[-3], sys.argv[-2], sys.argv[-1]
HEIGHT = 1.83
TARGET = 60000
COLOUR_SIZE, DETAIL_SIZE = 4096, 2048
os.makedirs(OUT, exist_ok=True)


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


def select_only(*objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[-1]


BAKED = os.path.join(OUT, "AubinTripo_baked.blend")
RESUME = os.path.exists(BAKED) and all(os.path.exists(os.path.join(OUT, "AubinTripo_" + m + ".png")) for m in ("BaseColor", "Normal", "ORM"))

# ------------------------------------------------------------ 1. source

bpy.ops.wm.read_factory_settings(use_empty=True)
if RESUME:
    # The bake takes minutes and its maps belong to this exact low mesh: reuse both.
    bpy.ops.wm.open_mainfile(filepath=BAKED)

def bake_low():
    global high, low
    bpy.ops.import_scene.gltf(filepath=SOURCE)
    high = next(o for o in bpy.data.objects if o.type == "MESH")
    high.name = "TripoSource"
    top = max((high.matrix_world @ Vector(c)).z for c in high.bound_box)
    high.matrix_world = Matrix.Rotation(math.radians(-90), 4, "Z") @ Matrix.Scale(HEIGHT / top, 4) @ high.matrix_world
    select_only(high)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    print("TRIPO source", tris(high), "triangles, scaled to", HEIGHT, "m")

    # ------------------------------------------------------------ 2. low-poly and bake

    low = high.copy()
    low.data = high.data.copy()
    low.name = "Aubin"
    bpy.context.scene.collection.objects.link(low)
    bm = bmesh.new()
    bm.from_mesh(low.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.00002)
    bm.to_mesh(low.data)
    bm.free()
    for _ in range(3):
        if tris(low) <= TARGET * 1.05:
            break
        select_only(low)
        m = low.modifiers.new("decimate", "DECIMATE")
        m.ratio = TARGET / tris(low)
        bpy.ops.object.modifier_apply(modifier=m.name)
    print("TRIPO low", tris(low), "triangles")
    while low.data.uv_layers:
        low.data.uv_layers.remove(low.data.uv_layers[0])
    low.data.uv_layers.new(name="UVMap")
    select_only(low)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.002, area_weight=0.6)
    bpy.ops.object.mode_set(mode="OBJECT")
    for poly in low.data.polygons:
        poly.use_smooth = True

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    prefs = bpy.context.preferences.addons["cycles"].preferences
    try:
        prefs.compute_device_type = "METAL"
        prefs.get_devices()
        for d in prefs.devices:
            d.use = True
        scene.cycles.device = "GPU"
    except Exception as error:
        print("TRIPO baking on CPU:", error)
    scene.cycles.samples = 1
    bake = scene.render.bake
    bake.use_selected_to_active = True
    bake.cage_extrusion = 0.02
    bake.max_ray_distance = 0.06
    bake.margin = 8

    material = bpy.data.materials.new("AubinTripo")
    material.use_nodes = True
    low.data.materials.clear()
    low.data.materials.append(material)
    target_node = material.node_tree.nodes.new("ShaderNodeTexImage")


    def target(name, size, colour):
        image = bpy.data.images.new(name, size, size, alpha=False, float_buffer=not colour)
        image.colorspace_settings.name = "sRGB" if colour else "Non-Color"
        target_node.image = image
        material.node_tree.nodes.active = target_node
        return image


    source_tree = high.data.materials[0].node_tree
    principled = next(n for n in source_tree.nodes if n.type == "BSDF_PRINCIPLED")
    emission_in = principled.inputs["Emission Color"]
    principled.inputs["Emission Strength"].default_value = 1.0


    def emit(socket):
        for link in list(emission_in.links):
            source_tree.links.remove(link)
        source_tree.links.new(socket, emission_in)


    def run(kind, **extra):
        select_only(high, low)
        bpy.ops.object.bake(type=kind, **extra)


    def pixels(image):
        return np.array(image.pixels[:], dtype=np.float32).reshape(image.size[1], image.size[0], 4)


    base_socket = principled.inputs["Base Color"].links[0].from_socket
    rough_socket = principled.inputs["Roughness"].links[0].from_socket
    metal_socket = principled.inputs["Metallic"].links[0].from_socket

    colour = target("AubinTripo_BaseColor", COLOUR_SIZE, True)
    emit(base_socket)
    run("EMIT")
    colour.filepath_raw = os.path.join(OUT, "AubinTripo_BaseColor.png")
    colour.file_format = "PNG"
    colour.save()

    normal = target("AubinTripo_Normal", COLOUR_SIZE, False)
    run("NORMAL", normal_space="TANGENT")
    normal.filepath_raw = os.path.join(OUT, "AubinTripo_Normal.png")
    normal.file_format = "PNG"
    normal.save()

    rough = target("rough", DETAIL_SIZE, False)
    emit(rough_socket)
    run("EMIT")
    metal = target("metal", DETAIL_SIZE, False)
    emit(metal_socket)
    run("EMIT")
    occlusion = target("occlusion", DETAIL_SIZE, False)
    scene.cycles.samples = 64
    bake.use_selected_to_active = False
    select_only(low)
    bpy.ops.object.bake(type="AO")
    orm = bpy.data.images.new("AubinTripo_ORM", DETAIL_SIZE, DETAIL_SIZE, alpha=False)
    orm.colorspace_settings.name = "Non-Color"
    packed = np.ones((DETAIL_SIZE, DETAIL_SIZE, 4), dtype=np.float32)
    packed[..., 0] = pixels(occlusion)[..., 0]
    packed[..., 1] = pixels(rough)[..., 0]
    packed[..., 2] = pixels(metal)[..., 0]
    orm.pixels = packed.ravel()
    orm.filepath_raw = os.path.join(OUT, "AubinTripo_ORM.png")
    orm.file_format = "PNG"
    orm.save()
    print("TRIPO baked", COLOUR_SIZE, "colour and normal,", DETAIL_SIZE, "ORM")
    bpy.data.objects.remove(high, do_unlink=True)

    select_only(low)
    bpy.ops.wm.save_as_mainfile(filepath=BAKED)
    return low


low = bpy.data.objects["Aubin"] if RESUME else bake_low()

# ------------------------------------------------------------ 3. skeleton and skin

bpy.ops.import_scene.fbx(filepath=RIG)
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
donors = [o for o in bpy.data.objects if o.type == "MESH" and o.parent == rig]
low_points = [low.matrix_world @ v.co for v in low.data.vertices]


def donor_points():
    depsgraph = bpy.context.evaluated_depsgraph_get()
    result = []
    for o in donors:
        if any(k in o.name.lower() for k in ("eye", "teeth", "tongue", "lash", "brow")):
            continue
        e = o.evaluated_get(depsgraph)
        data = e.to_mesh()
        result += [o.matrix_world @ v.co for v in data.vertices]
        e.to_mesh_clear()
    return result


def tip(cloud, side, kind):
    """The hand tip (furthest out sideways) or the foot centre (lowest 4 cm), on one side (+1 is the left, +x)."""
    own = [p for p in cloud if p.x * side > 0.05]
    if kind == "hand":
        return max(own, key=lambda p: p.x * side)
    floor = min(p.z for p in own)
    feet = [p for p in own if p.z < floor + 0.04]
    return sum(feet, Vector()) / len(feet)


def head(name):
    return rig.matrix_world @ rig.pose.bones[name].head


select_only(rig)
bpy.ops.object.mode_set(mode="POSE")
for side, s in ((1, "l"), (-1, "r")):
    for root, kind in (("upperarm_" + s, "hand"), ("thigh_" + s, "foot")):
        want = tip(low_points, side, kind)
        have = tip(donor_points(), side, kind)
        pivot = head(root)
        a, b = (have - pivot), (want - pivot)
        bone = rig.pose.bones[root]
        turn = a.rotation_difference(b)
        world = rig.matrix_world.to_3x3()
        local = (bone.bone.matrix_local.to_3x3().inverted() @ world.inverted() @ turn.to_matrix() @ world @ bone.bone.matrix_local.to_3x3())
        bone.rotation_mode = "QUATERNION"
        bone.rotation_quaternion = local.to_quaternion() @ bone.rotation_quaternion
        stretch = b.length / max(a.length, 1e-4)
        bone.scale = Vector((stretch, stretch, stretch))
        bpy.context.view_layer.update()
        print("TRIPO fit", root, "turn", round(math.degrees(turn.angle), 1), "deg, stretch", round(stretch, 3))
bpy.ops.object.mode_set(mode="OBJECT")

# The posed donors, frozen as one mesh that keeps their weight groups.
frozen = []
depsgraph = bpy.context.evaluated_depsgraph_get()
for o in donors:
    if any(k in o.name.lower() for k in ("eye", "teeth", "tongue", "lash", "brow")):
        continue
    select_only(o)
    if o.data.shape_keys:
        bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
    for m in list(o.modifiers):
        if m.type == "ARMATURE":
            bpy.ops.object.modifier_apply(modifier=m.name)
    frozen.append(o)
select_only(*frozen)
bpy.ops.object.join()
donor = bpy.context.view_layer.objects.active
select_only(low)
transfer = low.modifiers.new("weights", "DATA_TRANSFER")
transfer.object = donor
transfer.use_vert_data = True
transfer.data_types_verts = {"VGROUP_WEIGHTS"}
transfer.vert_mapping = "POLYINTERP_NEAREST"
transfer.layers_vgroup_select_src = "ALL"
transfer.layers_vgroup_select_dst = "NAME"
bpy.ops.object.datalayout_transfer(modifier=transfer.name)
bpy.ops.object.modifier_apply(modifier=transfer.name)
bones = set(rig.data.bones.keys())
for group in list(low.vertex_groups):
    if group.name not in bones:
        low.vertex_groups.remove(group)
select_only(low)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
bpy.ops.object.vertex_group_limit_total(limit=4)
bpy.ops.object.vertex_group_normalize_all(lock_active=False)
for o in [o for o in bpy.data.objects if o.type == "MESH" and o != low]:
    bpy.data.objects.remove(o, do_unlink=True)

select_only(rig)
bpy.ops.object.mode_set(mode="POSE")
bpy.ops.pose.select_all(action="SELECT")
bpy.ops.pose.armature_apply(selected=False)
bpy.ops.object.mode_set(mode="OBJECT")
low.parent = rig
low.matrix_parent_inverse = rig.matrix_world.inverted()
low.modifiers.new("Armature", "ARMATURE").object = rig
print("TRIPO skinned on", len(rig.data.bones), "bones,", len(low.vertex_groups), "weight groups")

select_only(low, rig)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "AubinTripo.fbx"), use_selection=True, add_leaf_bones=False,
                         path_mode="STRIP", embed_textures=False, mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_ALL")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "AubinTripo.blend"))
print("TRIPO exported", tris(low), "triangles")
