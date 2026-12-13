"""Builds the original Aetherforge apprentice from CC0 parts plus original accessories.
Usage: blender -b -P build_hero.py -- <packs dir> <output dir> <preview dir>"""
import bpy, bmesh, glob, math, os, sys
import numpy as np
from mathutils import Vector

PACKS, OUT, PREVIEW = sys.argv[-3:]
OUTFIT = "modular-character-outfits-fantasy/*/Exports/glTF*/Modular Parts/Male_Ranger_%s.gltf"
BASE = "universal-base-characters/*/"


def find(pattern):
    return glob.glob(os.path.join(glob.escape(PACKS), pattern))[0]


def load(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = set(bpy.data.objects) - before
    rig = next(o for o in new if o.type == "ARMATURE")
    meshes = [o for o in new if o.type == "MESH" and o.vertex_groups]
    for o in new:
        if o is not rig and o not in meshes:
            bpy.data.objects.remove(o, do_unlink=True)
    return rig, meshes


def adopt(rig, source, meshes):
    """Rebind meshes to the shared skeleton: every part uses identical bone names and rest pose."""
    for m in meshes:
        world = m.matrix_world.copy()
        m.parent = rig
        m.matrix_world = world
        for mod in m.modifiers:
            if mod.type == "ARMATURE":
                mod.object = rig
    bpy.data.objects.remove(source, do_unlink=True)


def recolour_cloth(image):
    """Turns the green cloth into royal/midnight blue and warms the steel to aged gold."""
    image.scale(2048, 2048)
    px = np.empty(len(image.pixels), dtype=np.float32)
    image.pixels.foreach_get(px)
    px = px.reshape(-1, 4)
    r, g, b = px[:, 0].copy(), px[:, 1].copy(), px[:, 2].copy()
    top = np.maximum(np.maximum(r, g), b)
    green = np.clip((g - np.maximum(r, b)) / np.maximum(top, 1e-3) * 4, 0, 1)
    blue = np.stack([top * 0.34 + 0.02, top * 0.60 + 0.03, top * 1.02 + 0.07], 1)
    px[:, :3] = px[:, :3] * (1 - green[:, None]) + blue * green[:, None]
    low = np.minimum(np.minimum(r, g), b)
    metal = np.clip((0.22 - (top - low) / np.maximum(top, 1e-3)) * 8, 0, 1) * np.clip((top - 0.42) * 6, 0, 1)
    gold = np.stack([top * 0.95, top * 0.76, top * 0.42], 1)
    px[:, :3] = px[:, :3] * (1 - metal[:, None]) + gold * metal[:, None]
    image.pixels.foreach_set(np.clip(px, 0, 1).ravel())
    image.update()


def material(name, colour, roughness=0.85):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    s = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    s.inputs["Base Color"].default_value = (*colour, 1)
    s.inputs["Roughness"].default_value = roughness
    return m


def bind(obj, rig, weights):
    """weights: bone -> function(vertex world position) -> weight."""
    for bone, f in weights.items():
        group = obj.vertex_groups.new(name=bone)
        for v in obj.data.vertices:
            w = f(v.co)
            if w > 0:
                group.add([v.index], w, "REPLACE")
    obj.parent = rig
    obj.modifiers.new("Armature", "ARMATURE").object = rig


def mesh_object(name, bm, mat):
    data = bpy.data.meshes.new(name)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            l[uv].uv = (l.vert.co.x * 2 + l.vert.co.y, l.vert.co.z * 2)
    bm.to_mesh(data)
    bm.free()
    o = bpy.data.objects.new(name, data)
    data.materials.append(mat)
    bpy.context.scene.collection.objects.link(o)
    return o


def build_scarf(rig, neck):
    bm = bmesh.new()
    rings, sides = 48, 10
    # Two wrapped layers read as folded cloth instead of a single smooth tube.
    for layer, (radius, tube, height, phase) in enumerate(((0.104, 0.021, 0.018, 0.0), (0.092, 0.018, 0.046, 1.7))):
        grid = []
        for i in range(rings):
            a = math.tau * i / rings
            fold = 0.0022 * math.sin(a * 7 + phase) + 0.0015 * math.sin(a * 13 + phase)
            front = max(0.0, -math.sin(a))
            row = []
            for j in range(sides):
                t = math.tau * j / sides
                rad = radius + 0.012 * front + (tube * 0.75 + fold) * math.cos(t)
                z = neck.z + height + (tube + fold) * math.sin(t) - 0.020 * front + 0.005 * math.sin(a * 2 + phase)
                row.append(bm.verts.new((neck.x + rad * math.cos(a), neck.y - 0.006 + rad * math.sin(a), z)))
            grid.append(row)
        for i in range(rings):
            for j in range(sides):
                n, m = (i + 1) % rings, (j + 1) % sides
                bm.faces.new((grid[i][j], grid[n][j], grid[n][m], grid[i][m]))
    # Trailing end resting on the back, left of the spine.
    prev = None
    for k in range(15):
        s = k / 14
        y = neck.y + 0.112 + 0.050 * math.sin(min(1, s * 1.6) * math.pi / 2) + 0.004 * math.sin(s * 9)
        z = neck.z - 0.015 - 0.36 * s
        half = 0.042 + 0.022 * s
        row = []
        for side, depth in ((-1, 0), (0, 0.008), (1, 0), (1, -0.007), (0, 0), (-1, -0.007)):
            row.append(bm.verts.new((neck.x + 0.035 + side * half + 0.02 * s, y + depth, z + 0.012 * side)))
        if prev:
            for q in range(6):
                bm.faces.new((prev[q], prev[(q + 1) % 6], row[(q + 1) % 6], row[q]))
        else:
            bm.faces.new(row)
        prev = row
    bm.faces.new(prev)
    scarf = mesh_object("Hero_Scarf", bm, material("MI_HeroScarf", (0.42, 0.085, 0.022)))
    top, bottom = neck.z - 0.01, neck.z - 0.36
    blend = lambda co: min(1, max(0, (co.z - bottom) / (top - bottom)))
    bind(scarf, rig, {"neck_01": lambda c: 0.5 * blend(c) ** 3, "spine_03": lambda c: 1 - 0.5 * blend(c) ** 3})


def build_satchel(rig, hip):
    """Small artisan bag on the left hip with an original four-pointed emblem."""
    leather, dark = material("MI_HeroLeather", (0.22, 0.085, 0.032), 0.7), material("MI_HeroGold", (0.62, 0.40, 0.13), 0.38)
    centre = Vector((hip.x + 0.205, hip.y + 0.035, hip.z - 0.03))
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        taper = 0.88 if v.co.z > 0 else 1
        v.co = Vector((v.co.x * 0.075 * taper, v.co.y * 0.17 * taper, v.co.z * 0.145))
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.018, segments=3, affect="EDGES")
    flap = bmesh.ops.create_cube(bm, size=1)["verts"]
    for v in flap:
        v.co = Vector((v.co.x * 0.088, v.co.y * 0.172, v.co.z * 0.075 + 0.042))
    bmesh.ops.bevel(bm, geom=list({e for v in flap for e in v.link_edges}), offset=0.014, segments=2, affect="EDGES")
    for v in bm.verts:
        v.co += centre
    bag = mesh_object("Hero_Satchel", bm, leather)
    bind(bag, rig, {"pelvis": lambda c: 1})

    bm = bmesh.new()
    x = centre.x + 0.047
    star = []
    for i in range(8):
        a = math.tau * i / 8 + math.pi / 2
        r = 0.030 if i % 2 == 0 else 0.010
        star.append((centre.y + r * math.cos(a), centre.z + 0.012 + r * math.sin(a)))
    rim = [bm.verts.new((x, y, z)) for y, z in star]
    tip = bm.verts.new((x + 0.010, centre.y, centre.z + 0.012))
    for i in range(8):
        bm.faces.new((rim[i], rim[(i + 1) % 8], tip))
    bm.faces.new(rim)
    bind(mesh_object("Hero_Emblem", bm, dark), rig, {"pelvis": lambda c: 1})


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rig, parts = load(find(OUTFIT % "Body"))
    rig.name = "HeroRig"
    for part in ("Body_Belts", "Arms", "Arms_Bracer", "Legs", "Feet_Boots"):
        r, m = load(find(OUTFIT % part))
        adopt(rig, r, m)
    r, body = load(find(BASE + "Base Characters/Godot*/Superhero_Male_FullBody.gltf"))
    adopt(rig, r, body)
    for m in body:
        keep = {m.vertex_groups[n].index for n in ("Head", "neck_01") if n in m.vertex_groups}
        bm = bmesh.new()
        bm.from_mesh(m.data)
        layer = bm.verts.layers.deform.active
        drop = [v for v in bm.verts if sum(w for g, w in v[layer].items() if g in keep) < 0.35]
        bmesh.ops.delete(bm, geom=drop, context="VERTS")
        bm.to_mesh(m.data)
        bm.free()
        print("HEAD", m.name, len(m.data.vertices), [x.name for x in m.data.materials])
    r, m = load(find(BASE + "Hairstyles/Rigged to Head Bone/glTF*/Hair_SimpleParted.gltf"))
    adopt(rig, r, m)

    bones = rig.data.bones
    neck = rig.matrix_world @ bones["neck_01"].head_local
    hip = rig.matrix_world @ bones["pelvis"].head_local
    build_scarf(rig, neck)
    build_satchel(rig, hip)

    done = set()
    for image in bpy.data.images:
        if image.size[0] > 2048:
            (recolour_cloth if "Ranger_BaseColor" in image.name else lambda i: i.scale(2048, 2048))(image)
    # Merge duplicated imports of the same material so Unity sees one draw call per surface.
    for o in bpy.data.objects:
        if o.type != "MESH":
            continue
        for slot in o.material_slots:
            base = slot.material.name.split(".")[0]
            slot.material = bpy.data.materials.get(base, slot.material)
            done.add(slot.material.name)
        print("PART", o.name, len(o.data.vertices), [s.material.name for s in o.material_slots])

    os.makedirs(OUT + "/Textures", exist_ok=True)
    used = {n.image for name in done for n in bpy.data.materials[name].node_tree.nodes if n.type == "TEX_IMAGE" and n.image}
    for image in used:
        if image.size[0] == 0:
            print("TEX missing in source pack, skipped:", image.name)
            continue
        image.file_format = "PNG"
        image.save(filepath=f"{OUT}/Textures/{image.name.split('.')[0]}.png")
        print("TEX", image.name, tuple(image.size))

    bpy.ops.export_scene.fbx(filepath=OUT + "/Hero.fbx", object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
                             bake_anim=False, apply_scale_options="FBX_SCALE_ALL", use_tspace=True, mesh_smooth_type="FACE")
    preview()


def preview():
    sc = bpy.context.scene
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.75, 1)
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
    sun.data.energy, sun.rotation_euler = 3, (0.9, 0, 0.6)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    sc.collection.objects.link(sun)
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = 700, 900
    sc.render.engine = "BLENDER_EEVEE"
    half = math.pi / 2
    for n, loc, yaw in (("f", (0, -3.9, 0.95), 0), ("b", (0, 3.9, 1), math.pi), ("h", (0.45, -0.95, 1.62), 0.44), ("s", (2.2, -1.2, 1.1), 1.07)):
        cam.location, cam.rotation_euler = loc, (half, 0, yaw)
        sc.render.filepath = f"{PREVIEW}/hero_{n}.png"
        bpy.ops.render.render(write_still=True)


main()
