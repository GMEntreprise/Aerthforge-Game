"""Builds the two modular Aetherforge bodies from CC0 parts plus original pieces.
Every garment, hairstyle and skin region is its own skinned mesh on one shared skeleton.
Usage: blender -b -P build_characters.py -- <packs dir> <output dir> <preview dir or - to skip rendering>"""
import bpy, bmesh, glob, math, os, sys
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

PACKS, OUT, PREVIEW = sys.argv[-3:]
PARTS = "modular-character-outfits-fantasy/*/Exports/glTF*/Modular Parts/%s_%s.gltf"
BASE = "universal-base-characters/*/"
TEXTURES = {}

# Where each sleeve ends, where the hand starts, and how the scarf fits (metres).
BODIES = {
    "Male": dict(sleeve=0.50, wrist=0.715, scarf=1.0, kneepads="Feet_KneePads"),
    "Female": dict(sleeve=0.385, wrist=0.571, scarf=0.86, kneepads="Feet_Kneepads"),
}


def find(pattern):
    return sorted(glob.glob(os.path.join(glob.escape(PACKS), pattern)))[0]


# ------------------------------------------------------------------ geometry helpers

def coords(data):
    a = np.empty(len(data) * 3, dtype=np.float64)
    data.foreach_get("co", a)
    return a.reshape(-1, 3)


def load(path):
    """Imports one part and returns (rest matrices, meshes) with vertices baked in world space."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = set(bpy.data.objects) - before
    rig = next(o for o in new if o.type == "ARMATURE")
    rest = {b.name: rig.matrix_world @ b.matrix_local for b in rig.data.bones}
    meshes = [o for o in new if o.type == "MESH" and o.vertex_groups]
    for m in meshes:
        world = m.matrix_world.copy()
        m.parent = None
        m.modifiers.clear()
        m.data.transform(world, shape_keys=True)
        m.matrix_world = Matrix.Identity(4)
    for o in new:
        if o is not rig and o not in meshes:
            bpy.data.objects.remove(o, do_unlink=True)
    return rig, rest, meshes


def weights(o):
    w = np.zeros((len(o.data.vertices), len(o.vertex_groups)))
    for v in o.data.vertices:
        for g in v.groups:
            w[v.index, g.group] = g.weight
    total = w.sum(1, keepdims=True)
    return w / np.maximum(total, 1e-6)


def repose(o, source, target):
    """Moves a mesh from its own rest pose to the shared one through its skin weights."""
    w, p = weights(o), coords(o.data.vertices)
    h = np.c_[p, np.ones(len(p))]
    out = np.zeros_like(p)
    for g in o.vertex_groups:
        if w[:, g.index].any():
            m = np.array(target[g.name] @ source[g.name].inverted())
            out += w[:, g.index:g.index + 1] * (h @ m.T)[:, :3]
    o.data.vertices.foreach_set("co", out.ravel())
    o.data.update()


def keep(o, mask, name):
    """Copy of a mesh limited to the faces whose vertices all satisfy the mask."""
    c = o.copy()
    c.data = o.data.copy()
    c.name = c.data.name = name
    bpy.context.scene.collection.objects.link(c)
    bm = bmesh.new()
    bm.from_mesh(c.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not mask[v.index]], context="VERTS")
    bm.to_mesh(c.data)
    bm.free()
    return c


def join(name, objects):
    with bpy.context.temp_override(active_object=objects[0], selected_editable_objects=objects, object=objects[0], selected_objects=objects):
        if len(objects) > 1:
            bpy.ops.object.join()
    objects[0].name = objects[0].data.name = name
    return objects[0]


def inflate(o, amount):
    n = np.empty(len(o.data.vertices) * 3)
    o.data.vertices.foreach_get("normal", n)
    offset = n.reshape(-1, 3) * amount
    for block in (o.data.shape_keys.key_blocks if o.data.shape_keys else [None]):
        points = block.data if block else o.data.vertices
        points.foreach_set("co", (coords(points) + offset).ravel())
    o.data.update()


def refine_surface(o):
    """Refine the silhouette before authoring expression keys on the resulting topology."""
    assert o.data.shape_keys is None, o.name
    modifier = o.modifiers.new("Close-up topology", "SUBSURF")
    modifier.levels = 1
    modifier.boundary_smooth = "PRESERVE_CORNERS"
    with bpy.context.temp_override(object=o, active_object=o):
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    for polygon in o.data.polygons:
        polygon.use_smooth = True


def refine_boot_toes(o):
    """Taper the toe boxes without changing soles, ankle joints or medium-body morphs."""
    original = coords(o.data.vertices)
    p = original.copy()
    front = smooth(-p[:, 1], 0.045, 0.16)
    sole = smooth(p[:, 2], 0.01, 0.045)
    toe = front * sole * (1 - smooth(p[:, 2], 0.09, 0.14))
    side = np.sign(p[:, 0])
    p[:, 0] += (side * 0.105 - p[:, 0]) * toe * 0.15
    p[:, 2] -= 0.008 * toe
    change_rest_shape(o, p - original)


def change_rest_shape(o, delta):
    """Move the rest mesh and every authored size key by the same amount."""
    for block in (o.data.shape_keys.key_blocks if o.data.shape_keys else [None]):
        points = block.data if block else o.data.vertices
        points.foreach_set("co", (coords(points) + delta).ravel())
    o.data.update()


def travel_belt(o):
    """Keep the lower functional belt and its hardware, grouped by the source mesh islands."""
    p = coords(o.data.vertices)
    cut = (p[:, 2].min() + p[:, 2].max()) / 2
    neighbours = [[] for _ in p]
    for edge in o.data.edges:
        a, b = edge.vertices
        neighbours[a].append(b)
        neighbours[b].append(a)
    visited = set()
    lower = np.zeros(len(p), dtype=bool)
    for vertex in range(len(p)):
        if vertex in visited:
            continue
        visited.add(vertex)
        island = [vertex]
        for item in island:
            for adjacent in neighbours[item]:
                if adjacent not in visited:
                    visited.add(adjacent)
                    island.append(adjacent)
        if p[island, 2].mean() < cut:
            lower[island] = True
    return keep(o, lower, "TravelBelt")


def tailor_travel_tunic(o, rest):
    """Give the travel coat a dropped shoulder and a longer opening over each leg."""
    p = coords(o.data.vertices)
    x, y, z = p.T
    arm = rest["upperarm_l"].translation
    pelvis = rest["pelvis"].translation
    shoulder = np.exp(-0.5 * ((abs(x) - arm.x - 0.012) / 0.040) ** 2)
    shoulder *= smooth(z - arm.z, 0.037, 0.095)
    hem = 1 - smooth(z - pelvis.z, 0.015, 0.133)
    folds = np.sin(abs(x) * 58 + (y - pelvis.y) * 18)
    delta = np.zeros_like(p)
    delta[:, 0] = np.sign(x) * (hem * 0.014 - shoulder * 0.007)
    delta[:, 1] = hem * (y - pelvis.y) * 0.16
    delta[:, 2] = -shoulder * 0.037 - hem * (0.100 + folds * 0.008)
    change_rest_shape(o, delta)

    # Each free side follows its own thigh through a step, while the seam stays on the pelvis.
    skin = weights(o)
    influence = hem * smooth(abs(x), 0.012, 0.091) * 0.68
    left = influence * (x > 0)
    right = influence * (x < 0)
    groups = {g.name: skin[:, g.index] * (1 - influence) for g in o.vertex_groups}
    for bone, fraction in (("thigh_l", left), ("thigh_r", right)):
        groups[bone] = groups.get(bone, np.zeros(len(x))) + fraction
    bind(o, None, groups)


def bind(o, rig, assign):
    """assign: bone name -> array of weights."""
    o.vertex_groups.clear()
    for bone, w in assign.items():
        g = o.vertex_groups.new(name=bone)
        for i in np.nonzero(np.asarray(w) > 1e-4)[0]:
            g.add([int(i)], float(w[i]), "REPLACE")


def mesh_object(name, bm, mat, uv_scale=3.0):
    data = bpy.data.meshes.new(name)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            if l[uv].uv.length == 0:
                l[uv].uv = ((l.vert.co.x + l.vert.co.y * 0.5) * uv_scale, l.vert.co.z * uv_scale)
    bm.to_mesh(data)
    bm.free()
    o = bpy.data.objects.new(name, data)
    data.materials.append(mat)
    bpy.context.scene.collection.objects.link(o)
    return o


def material(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
    return m


def use(o, name):
    o.data.materials.clear()
    o.data.materials.append(material(name))


def smooth(x, lo, hi):
    t = np.clip((x - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ textures

def pixels(path, size=None):
    image = bpy.data.images.load(path, check_existing=False)
    if size and image.size[0] != size:
        image.scale(size, size)
    px = np.empty(len(image.pixels), dtype=np.float32)
    image.pixels.foreach_get(px)
    w, h = image.size
    bpy.data.images.remove(image)
    return px.reshape(h, w, 4)


def write(name, px, colour=True):
    h, w = px.shape[:2]
    image = bpy.data.images.new(name, w, h, alpha=True)
    image.alpha_mode = "CHANNEL_PACKED"
    if not colour:
        image.colorspace_settings.name = "Non-Color"
    image.pixels.foreach_set(np.clip(px, 0, 1).astype(np.float32).ravel())
    image.file_format = "PNG"
    image.filepath_raw = f"{OUT}/Textures/{name}.png"
    image.save()
    TEXTURES[name] = image


def neutral(px, region, name):
    """Stores the region as grey, so that one multiplied tint gives it any colour. Returns the original tint."""
    v = px[..., :3].max(-1)
    k = 0.82 / np.percentile(v[region > 0.5], 95)
    tint = (px[..., :3] / np.maximum(v, 1e-3)[..., None])[region > 0.5].mean(0) / k
    grey = np.repeat((v * k)[..., None], 3, -1)
    px[..., :3] = px[..., :3] * (1 - region[..., None]) + grey * region[..., None]
    print("TINT", name, "#" + "".join("%02X" % int(round(min(c, 1) * 255)) for c in tint), tint.round(3))
    return px


def surface_axes(size):
    axis = np.arange(size, dtype=np.float32) / size
    return axis[None, :] * math.tau, axis[:, None] * math.tau


def add_normal_relief(px, height, strength):
    """Combine fine-height gradients with the existing Unity tangent-space normal map."""
    n = px[..., :3] * 2 - 1
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n[..., 0] -= dx * np.maximum(n[..., 2], 0)
    n[..., 1] -= dy * np.maximum(n[..., 2], 0)
    n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-5)
    px[..., :3] = 0.5 + n * 0.5
    return px


def build_textures():
    os.makedirs(OUT + "/Textures", exist_ok=True)
    cloth = "modular-character-outfits-fantasy/*/Textures/%s/T_%s_%s.png"
    for outfit in ("Ranger", "Peasant"):
        px = pixels(find(cloth % (outfit, outfit, "BaseColor")), 2048)
        r, g, b = px[..., 0], px[..., 1], px[..., 2]
        top, low = px[..., :3].max(-1), px[..., :3].min(-1)
        saturation = (top - low) / np.maximum(top, 1e-3)
        metal = np.clip((0.22 - saturation) * 8, 0, 1) * np.clip((top - 0.42) * 6, 0, 1)
        if outfit == "Ranger":
            main = np.clip((g - np.maximum(r, b)) / np.maximum(top, 1e-3) * 4, 0, 1)
        else:
            metal *= np.clip((b - r) * 12 + 0.4, 0, 1)
            main = np.clip((top - 0.46) * 8, 0, 1) * np.clip((0.42 - saturation) * 8, 0, 1) * (1 - metal)
        leather = np.clip(1 - main - metal, 0, 1)
        gold = np.stack([top * 0.95, top * 0.76, top * 0.42], -1)
        px[..., :3] = px[..., :3] * (1 - metal[..., None]) + gold * metal[..., None]
        px = neutral(px, main, outfit + " cloth")
        px = neutral(px, leather, outfit + " leather")
        # Warp and weft belong to dyed textile. Leather has a wider, irregular grain.
        u, v = surface_axes(2048)
        phase = np.sin(u * 5 + v * 3)
        warp = np.sin(u * 285 + 1.65 * phase)
        weft = np.sin(v * 260 + 1.10 * phase)
        twill = warp * (0.65 + 0.35 * weft) + 0.45 * weft
        grain = np.sin(u * 173 + v * 123 + phase * 7) * np.sin(u * 91 - v * 153)
        fibres = main * twill + leather * grain * 0.38
        mottling = np.sin(u * 12 + v * 19) * np.cos(u * 5 - v * 17)
        px[..., :3] *= (1 + fibres * 0.018 + (main + leather) * mottling * 0.032)[..., None]
        write(f"T_{outfit}_BaseColor", px)
        write(f"T_{outfit}_Mask", np.stack([main, leather, metal, np.ones_like(main)], -1), False)
        normal = pixels(find(cloth % (outfit, outfit, "Normal")), 2048)
        write(f"T_{outfit}_Normal", add_normal_relief(normal, fibres, 0.065), False)
        orm = pixels(find(cloth % (outfit, outfit, "ORM")), 2048)
        orm[..., 1] = np.clip(orm[..., 1] + main * 0.12 + leather * mottling * 0.045, 0, 1)
        write(f"T_{outfit}_ORM", orm, False)

    skins = BASE + "Base Characters/Textures/%s"
    for body, light, dark in (("Male", "T_Superhero_Male_Ligh.png", "T_Superhero_Male_Dark.png"), ("Female", "T_Superhero_Female_Light_BaseColor.png", "T_Superhero_Female_Dark_BaseColor.png")):
        px = pixels(find(skins % light), 2048)
        linear = px[..., :3] ** 2.2
        face = linear[int(2048 * 0.70):int(2048 * 0.92), int(2048 * 0.08):int(2048 * 0.28)].reshape(-1, 3)
        mean = np.median(face, 0)
        print("SKIN", body, "light", (mean ** (1 / 2.2)).round(3), "dark", np.median(pixels(find(skins % dark), 2048)[int(2048 * 0.70):int(2048 * 0.92), int(2048 * 0.08):int(2048 * 0.28), :3].reshape(-1, 3), 0).round(3))
        px[..., :3] = np.clip(linear / mean * 0.5, 0, 1) ** (1 / 2.2)
        u, v = surface_axes(2048)
        patches = np.sin(u * 19 + v * 13) * np.sin(u * 11 - v * 28)
        pores = np.sin(u * 233 + np.cos(v * 149) * 2) * np.sin(v * 257 + np.sin(u * 161) * 1.5)
        px[..., :3] *= 1 + patches[..., None] * np.array([0.030, 0.014, 0.009]) - pores[..., None] * 0.008
        write(f"T_Skin_{body}_BaseColor", px)
        normal = pixels(find(skins % f"Normals Unity*/T_Superhero_{body}_Normal.png"), 2048)
        write(f"T_Skin_{body}_Normal", add_normal_relief(normal, pores, 0.038), False)
        write(f"T_Skin_{body}_Roughness", pixels(find(skins % f"T_Superhero_{body}_Roughness.png"), 1024), False)

    for i in (1, 2):
        px = pixels(find(skins % f"T_Hair_{i}_BaseColor.png"), 1024)
        grey = px[..., :3] @ np.array([0.3, 0.59, 0.11], dtype=np.float32)
        u, v = surface_axes(1024)
        locks = np.sin(u * 34 + np.cos(v * 3) * 1.75)
        strands = np.sin(u * 197 + np.sin(v * 2) * 4 + locks * 0.62)
        px[..., :3] = (grey * (1 + locks * 0.025 + strands * 0.065))[..., None]
        write(f"T_Hair_{i}_BaseColor", px)
        normal = pixels(find(skins % f"Normals Unity*/T_Hair_{i}_Normal.png"), 1024)
        write(f"T_Hair_{i}_Normal", add_normal_relief(normal, strands, 0.080), False)

    px = pixels(find(skins % "T_Eye_Brown.png"))
    h, w = px.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    radius = np.hypot((xx + 0.5) / w - 0.5, (yy + 0.5) / h - 0.5)
    top, low = px[..., :3].max(-1), px[..., :3].min(-1)
    iris = (radius < 0.105) * np.clip((top - low) / np.maximum(top, 1e-3) * 4 - 0.8, 0, 1)
    px = neutral(px, iris, "iris")
    angle = np.arctan2((yy + 0.5) / h - 0.5, (xx + 0.5) / w - 0.5)
    fibres = np.sin(angle * 47 + radius * 95) * np.sin(angle * 23 - radius * 53)
    iris_edge = smooth(radius, 0.076, 0.105)
    px[..., :3] *= (1 + iris * (0.10 * fibres - 0.18 * iris_edge))[..., None]
    write("T_Eye_BaseColor", px)
    write("T_Eye_Mask", np.stack([iris, iris * 0, iris * 0, np.ones_like(iris)], -1), False)

    # Woven cloth for the original scarves.
    n = 512
    yy, xx = np.mgrid[0:n, 0:n] / n
    warp, weft = np.sin(xx * math.tau * 64), np.sin(yy * math.tau * 64)
    weave = np.where(np.sin((xx + yy) * math.tau * 32) > 0, warp, weft)
    rng = np.random.default_rng(3)
    grain = rng.normal(0, 1, (n, n))
    grey = np.clip(0.80 + 0.07 * weave + 0.03 * grain, 0, 1)
    write("T_Scarf_BaseColor", np.stack([grey, grey, grey, np.ones_like(grey)], -1))
    gx, gy = np.roll(weave, -1, 1) - np.roll(weave, 1, 1), np.roll(weave, -1, 0) - np.roll(weave, 1, 0)
    normal = np.stack([-gx * 0.35, -gy * 0.35, np.ones_like(gx)], -1)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    write("T_Scarf_Normal", np.concatenate([normal * 0.5 + 0.5, np.ones((n, n, 1))], -1), False)


# ------------------------------------------------------------------ faces

def landmarks(head, eyes):
    p, e = coords(head.data.vertices), coords(eyes.data.vertices)
    eye = e[e[:, 0] > 0].mean(0)
    front = p[(abs(p[:, 0]) < 0.012) & (p[:, 2] < eye[2] + 0.02) & (p[:, 2] > eye[2] - 0.16)]
    nose = front[np.argmin(front[:, 1])]
    below = front[(front[:, 2] < nose[2] - 0.035) & (front[:, 1] < nose[1] + 0.055)]
    chin = below[np.argmin(below[:, 2])]
    print("FACE eye", eye.round(3), "nose", nose.round(3), "chin", chin.round(3), "top", p[:, 2].max().round(3))
    return dict(eye=eye, nose=nose, chin=chin, top=p[:, 2].max())


def define_face_planes(head, marks):
    """Small rest-pose offsets on cheek, chin and lips, with the eye sockets protected."""
    p = coords(head.data.vertices)
    eye, nose, chin = marks["eye"], marks["nose"], marks["chin"]
    x, y, z = p.T
    near_front = smooth(-y, -eye[1] - 0.057, -eye[1] - 0.015)
    cheek = np.exp(-0.5 * ((abs(x) - eye[0] - 0.010) / 0.015) ** 2
                   -0.5 * ((z - eye[2] + 0.037) / 0.014) ** 2)
    mouth_z = (nose[2] + chin[2]) / 2 + 0.006
    lip = np.exp(-0.5 * (x / 0.023) ** 2 - 0.5 * ((z - mouth_z + 0.003) / 0.006) ** 2)
    chin_round = np.exp(-0.5 * (x / 0.026) ** 2 - 0.5 * ((z - chin[2] - 0.012) / 0.015) ** 2)
    d = np.zeros_like(p)
    d[:, 1] = near_front * (0.0025 * cheek - 0.0015 * lip - 0.0015 * chin_round)
    head.data.vertices.foreach_set("co", (p + protect_eyes(p, marks, d)).ravel())
    head.data.update()


def face_field(p, marks, kind):
    """Smooth displacement of facial proportions. The same field moves skin, brows and beard together."""
    eye, nose, chin = marks["eye"], marks["nose"], marks["chin"]
    x, y, z = p[:, 0], p[:, 1], p[:, 2]
    side = np.sign(x)
    ball = lambda c, r: np.exp(-((p - np.array(c)) ** 2).sum(1) / (2 * r * r))
    front = smooth(-y, -(eye[1] + 0.075), -(eye[1] + 0.02))
    jaw = np.exp(-((z - (chin[2] + 0.032)) / 0.026) ** 2 / 2) * front * smooth(abs(x), 0.012, 0.045)
    cheek = np.exp(-((z - (eye[2] - 0.038)) / 0.017) ** 2 / 2) * front * smooth(abs(x), 0.022, 0.052)
    chin_ball, nose_ball = ball(chin, 0.020), ball(nose, 0.013)
    brow = np.exp(-((z - (eye[2] + 0.022)) / 0.010) ** 2 / 2) * smooth(-y, -(eye[1] + 0.012), -(eye[1] - 0.012)) * smooth(0.058 - abs(x), 0, 0.02)
    lip = ball((0, nose[1] + 0.013, (nose[2] + chin[2]) / 2 + 0.004), 0.016)
    d = np.zeros_like(p)
    recipe = {  # jaw out, cheek out, chin down, chin forward, nose forward, nose width, brow forward, lips forward
        "Soft": (-0.0035, 0.0030, -0.0050, 0.0000, -0.0030, -0.10, -0.0015, 0.0020),
        "Angular": (0.0050, 0.0035, 0.0040, 0.0020, 0.0010, 0.00, 0.0020, -0.0008),
        "Slender": (-0.0060, -0.0020, 0.0050, 0.0010, 0.0015, -0.14, 0.0000, 0.0000),
        "Broad": (0.0070, 0.0050, -0.0020, 0.0000, 0.0010, 0.28, 0.0010, 0.0015),
        "Marked": (0.0015, 0.0030, 0.0020, 0.0045, 0.0060, 0.12, 0.0030, -0.0005),
    }[kind]
    jaw_out, cheek_out, chin_down, chin_fwd, nose_fwd, nose_width, brow_fwd, lip_fwd = (v * 1.5 for v in recipe)
    d[:, 0] += side * (jaw * jaw_out + cheek * cheek_out) + x * nose_ball * nose_width
    d[:, 1] -= chin_ball * chin_fwd + nose_ball * nose_fwd + brow * brow_fwd + lip * lip_fwd
    d[:, 2] -= chin_ball * chin_down
    # The eyeballs do not move, so neither does the skin around them.
    for s in (1, -1):
        d *= 1 - np.exp(-(((p - np.array((s * eye[0], eye[1], eye[2]))) / np.array((0.019, 0.03, 0.011))) ** 2).sum(1) / 2)[:, None]
    return d


FACES = ("Soft", "Angular", "Slender", "Broad", "Marked")


def protect_eyes(p, marks, d):
    """The eyeballs do not move, so neither does the skin right around them."""
    eye = marks["eye"]
    for s in (1, -1):
        d *= 1 - np.exp(-(((p - np.array((s * eye[0], eye[1], eye[2]))) / np.array((0.019, 0.03, 0.011))) ** 2).sum(1) / 2)[:, None]
    return d


def feature_fields(p, marks):
    """One unit of each facial proportion, for the sliders of the character creator. Same falloffs as the face shapes."""
    eye, nose, chin = marks["eye"], marks["nose"], marks["chin"]
    x, y, z = p[:, 0], p[:, 1], p[:, 2]
    side = np.sign(x)
    ball = lambda c, r: np.exp(-((p - np.array(c)) ** 2).sum(1) / (2 * r * r))
    front = smooth(-y, -(eye[1] + 0.075), -(eye[1] + 0.02))
    jaw = np.exp(-((z - (chin[2] + 0.032)) / 0.026) ** 2 / 2) * front * smooth(abs(x), 0.012, 0.045)
    cheek = np.exp(-((z - (eye[2] - 0.038)) / 0.017) ** 2 / 2) * front * smooth(abs(x), 0.022, 0.052)
    chin_ball, nose_ball = ball(chin, 0.020), ball(nose, 0.013)
    lip = ball((0, nose[1] + 0.013, (nose[2] + chin[2]) / 2 + 0.004), 0.016)
    fields = {}
    d = np.zeros_like(p); d[:, 0] = side * jaw * 0.008; fields["Jaw_Wide"] = d
    d = np.zeros_like(p); d[:, 2] = -chin_ball * 0.008; d[:, 1] = -chin_ball * 0.003; fields["Chin_Long"] = d
    d = np.zeros_like(p); d[:, 0] = x * nose_ball * 0.35; fields["Nose_Wide"] = d
    d = np.zeros_like(p); d[:, 1] = -nose_ball * 0.007; fields["Nose_Long"] = d
    d = np.zeros_like(p); d[:, 0] = side * cheek * 0.006; d[:, 2] = cheek * 0.003; fields["Cheeks_High"] = d
    d = np.zeros_like(p); d[:, 1] = -lip * 0.0045; fields["Lips_Full"] = d
    return {k: protect_eyes(p, marks, v) for k, v in fields.items()}


def expression_fields(p, marks, lashes_only=False):
    """Blinking and a few expressions, added on top of the chosen face so that it is never lost."""
    eye, nose, chin = marks["eye"], marks["nose"], marks["chin"]
    x, y, z = p[:, 0], p[:, 1], p[:, 2]
    mouth = (nose[2] + chin[2]) / 2
    ball = lambda c, r: np.exp(-((p - np.array(c)) ** 2).sum(1) / (2 * r * r))
    fields = {k: np.zeros_like(p) for k in ("Blink", "Smile", "Surprise", "Curious")}
    for s in (1, -1):
        wx = np.exp(-((x - s * eye[0]) / 0.013) ** 2)
        before = (y < eye[1] + 0.006).astype(float)
        upper = smooth(z, eye[2] - 0.001, eye[2] + 0.003) * (1 - smooth(z, eye[2] + 0.010, eye[2] + 0.018)) * before * wx
        lower = smooth(z, eye[2] - 0.013, eye[2] - 0.008) * (1 - smooth(z, eye[2] - 0.004, eye[2] - 0.001)) * before * wx
        fields["Blink"][:, 2] += -(z - (eye[2] - 0.0065)) * upper + (eye[2] - 0.0055 - z) * 0.45 * lower
        fields["Blink"][:, 1] += -0.0018 * upper
        fields["Surprise"][:, 2] += 0.0016 * upper
    if lashes_only:
        keep_lashes = (z < eye[2] + 0.0135).astype(float)[:, None]
        fields["Blink"] *= keep_lashes
    brow = np.exp(-((z - (eye[2] + 0.022)) / 0.010) ** 2 / 2) * smooth(0.058 - abs(x), 0, 0.02) * (y < eye[1] + 0.02)
    fields["Surprise"][:, 2] += 0.004 * brow
    jaw = smooth(mouth - 0.002 - z, 0.0, 0.006) * smooth(0.045 - abs(x), 0.0, 0.015) * (y < chin[1] + 0.03)
    fields["Surprise"][:, 2] -= 0.0028 * jaw
    fields["Curious"][:, 2] += 0.0045 * brow * (x > 0)
    for s in (1, -1):
        corner = ball((s * 0.021, nose[1] + 0.016, mouth), 0.011)
        fields["Smile"][:, 2] += 0.0058 * corner
        fields["Smile"][:, 1] += 0.0032 * corner
        fields["Smile"][:, 0] += s * 0.0026 * corner
        fields["Smile"][:, 2] += 0.0024 * ball((s * 0.032, nose[1] + 0.006, eye[2] - 0.032), 0.014)
    return fields


def add_features(o, marks):
    p = coords(o.data.vertices)
    for name, field in feature_fields(p, marks).items():
        add_key(o, name, field)


def add_expressions(o, marks, lashes_only=False):
    p = coords(o.data.vertices)
    for name, field in expression_fields(p, marks, lashes_only).items():
        add_key(o, name, field)


def add_brow_shapes(o, marks):
    """Arched brows rise towards the outer third; straight brows lose their curve."""
    p = coords(o.data.vertices)
    brow = (p[:, 2] > marks["eye"][2] + 0.0135).astype(float)
    ax = abs(p[:, 0])
    d = np.zeros_like(p)
    d[:, 2] = 0.0048 * np.exp(-((ax - 0.032) / 0.011) ** 2) * brow
    add_key(o, "Brow_Arched", d)
    d = np.zeros_like(p)
    d[:, 2] = -0.0028 * smooth(ax, 0.026, 0.05) * brow + 0.0012 * (1 - smooth(ax, 0.012, 0.03)) * brow
    add_key(o, "Brow_Straight", d)


def add_key(o, name, offset):
    if not o.data.shape_keys:
        o.shape_key_add(name="Basis", from_mix=False)
    key = o.shape_key_add(name=name, from_mix=False)
    base = coords(o.data.shape_keys.key_blocks[0].data)
    key.data.foreach_set("co", (base + offset).ravel())
    key.value = 0


def add_faces(o, marks):
    p = coords(o.data.vertices)
    for kind in FACES:
        add_key(o, "Face_" + kind, face_field(p, marks, kind))


def add_brows(o, marks):
    """Thicker or thinner brows around their own centre line."""
    p = coords(o.data.vertices)
    middle = np.zeros(len(p))
    # The mesh also carries the eyelashes, which must not move.
    brow = p[:, 2] > marks["eye"][2] + 0.0135
    for s in (1, -1):
        index = np.nonzero((np.sign(p[:, 0]) == s) & brow)[0]
        fit = np.polyfit(p[index, 0], p[index, 2], 3)
        middle[index] = np.polyval(fit, p[index, 0])
    for name, k in (("Brow_Thick", 0.42), ("Brow_Thin", -0.45)):
        d = np.zeros_like(p)
        d[:, 2] = (p[:, 2] - middle) * k * brow
        add_key(o, name, d)


def paint_marks(body, head, marks):
    """Freckles, scar, star and stripes, projected on the face from the front and painted in its UV space."""
    size = 1024
    out = np.zeros((size, size, 4), dtype=np.float32)
    mesh = head.data
    mesh.calc_loop_triangles()
    p = coords(mesh.vertices)
    uv = mesh.uv_layers.active.data
    tris = [(t.vertices[:], [uv[l].uv.copy() for l in t.loops]) for t in mesh.loop_triangles]
    tree = BVHTree.FromPolygons([Vector(v) for v in p], [t[0] for t in tris])

    def splat(x, z, radius, channel, strength=1.0):
        hit, normal, index, _ = tree.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
        if hit is None or normal.y > -0.25:
            return
        vs, uvs = tris[index]
        a, b, c = (Vector(p[i]) for i in vs)
        n = (b - a).cross(c - a)
        wa, wb = (b - hit).cross(c - hit).dot(n) / n.length_squared, (c - hit).cross(a - hit).dot(n) / n.length_squared
        u = uvs[0] * wa + uvs[1] * wb + uvs[2] * (1 - wa - wb)
        uv_area = abs((uvs[1] - uvs[0]).cross(uvs[2] - uvs[0]))
        r = radius * math.sqrt(uv_area / max(n.length, 1e-12)) * size
        cx, cy = u.x * size, u.y * size
        x0, x1, y0, y1 = int(cx - r - 2), int(cx + r + 3), int(cy - r - 2), int(cy + r + 3)
        yy, xx = np.mgrid[max(y0, 0):min(y1, size), max(x0, 0):min(x1, size)]
        disc = np.clip(r + 0.5 - np.hypot(xx + 0.5 - cx, yy + 0.5 - cy), 0, 1) * strength
        view = out[max(y0, 0):min(y1, size), max(x0, 0):min(x1, size), channel]
        np.maximum(view, disc, out=view)

    rng = np.random.default_rng(11)
    eye, nose, chin = marks["eye"], marks["nose"], marks["chin"]
    for _ in range(230):
        x = rng.normal(0, 0.030)
        z = eye[2] - 0.030 + rng.normal(0, 0.009) - abs(x) * 0.08
        if z < eye[2] - 0.011:
            splat(x, z, rng.uniform(0.0005, 0.0011), 0, rng.uniform(0.35, 0.9))
    for t in np.linspace(0, 1, 160):
        splat(0.047 - 0.016 * t + 0.002 * math.sin(t * 5), eye[2] - 0.016 - 0.044 * t, 0.0009 * math.sin(math.pi * (0.1 + 0.8 * t)) + 0.0003, 1)
    centre = eye[2] + 0.052
    for u in np.linspace(-1, 1, 81):
        for v in np.linspace(-1, 1, 81):
            if abs(u) ** 0.55 + abs(v) ** 0.55 < 1:
                splat(u * 0.0085, centre + v * 0.013, 0.0003, 2)
    for s in (1, -1):
        for row in range(2):
            for t in np.linspace(0, 1, 110):
                splat(s * (0.027 + 0.031 * t), eye[2] - 0.025 - 0.0085 * row + 0.006 * t, 0.0021 * (1 - 0.45 * t), 3)
    write(f"T_Marks_{body}", out, False)


# ------------------------------------------------------------------ hair

def head_box(head, marks):
    p = coords(head.data.vertices)
    skull = p[p[:, 2] > marks["eye"][2] + 0.01]
    ears = p[(p[:, 2] > marks["eye"][2] - 0.01)]
    return skull.min(0), skull.max(0)


def fit(o, source, target):
    """Fits a hairstyle made for another head by matching the skulls."""
    (a0, a1), (b0, b1) = source, target
    scale = (b1 - b0) / (a1 - a0)
    p = (coords(o.data.vertices) - (a0 + a1) / 2) * scale + (b0 + b1) / 2
    o.data.vertices.foreach_set("co", p.ravel())
    o.data.update()


def tail_weights(p, start, bones, head="Head"):
    """Everything above start follows the head; below, weight slides down the chain."""
    depth = (start - p[:, 2])
    length = max(depth.max(), 1e-3)
    t = np.clip(depth / length, 0, 1) * len(bones)
    result = {head: 1 - smooth(t, 0.0, 1.0)}
    for i, bone in enumerate(bones):
        w = smooth(t, i, i + 1) if i == 0 else smooth(t, i - 0.0, i + 1)
        following = smooth(t, i + 1, i + 2) if i + 1 < len(bones) else 0
        result[bone] = np.maximum(w - following, 0)
    total = sum(result.values())
    return {b: w / total for b, w in result.items()}


def derive(o, name):
    c = o.copy()
    c.data = o.data.copy()
    c.name = c.data.name = name
    bpy.context.scene.collection.objects.link(c)
    return c


def lengthen(o, marks, factor, wave):
    p = coords(o.data.vertices)
    level = marks["eye"][2] - 0.035
    depth = np.maximum(level - p[:, 2], 0)
    angle = np.arctan2(p[:, 0], p[:, 1])
    back = smooth(p[:, 1], marks["eye"][1] + 0.03, marks["eye"][1] + 0.12)
    stretch = 1 + (factor - 1) * (0.35 + 0.65 * back)
    p[:, 2] -= depth * (stretch - 1)
    down = np.maximum(level - p[:, 2], 0)
    out = np.c_[np.sin(angle), np.cos(angle), np.zeros(len(p))]
    p += out * (wave * np.sin(down * 62 + angle * 3) * smooth(down, 0.01, 0.07))[:, None]
    # Long hair rests on the back instead of crossing the shoulders.
    p[:, 1] += back * smooth(down, 0.06, 0.22) * 0.040
    p[:, 0] *= 1 - 0.16 * smooth(down, 0.10, 0.30)
    o.data.vertices.foreach_set("co", p.ravel())
    o.data.update()


def strand_uv(bm, scale=1.0):
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    return uv


def curls(cap, marks):
    """Original curly hairstyle: overlapping spiral locks grown from the scalp of the short cut."""
    data = cap.data
    data.calc_loop_triangles()
    p = coords(data.vertices)
    areas = np.array([t.area for t in data.loop_triangles])
    rng = np.random.default_rng(21)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    centre = np.array((0, marks["eye"][1] + 0.085, marks["eye"][2] + 0.025))
    placed = []
    for index in rng.choice(len(areas), 2600, p=areas / areas.sum()):
        t = data.loop_triangles[int(index)]
        r1, r2 = math.sqrt(rng.random()), rng.random()
        a, b, c = (p[i] for i in t.vertices)
        point = a * (1 - r1) + b * r1 * (1 - r2) + c * r1 * r2
        if any(np.linalg.norm(point - q) < 0.0150 for q in placed):
            continue
        placed.append(point)
        outward = Vector(point - centre).normalized()
        high = float(smooth(np.array([point[2]]), marks["eye"][2] - 0.02, marks["eye"][2] + 0.09)[0])
        radius = rng.uniform(0.0085, 0.0115) * (0.75 + 0.45 * high)
        side = outward.orthogonal().normalized()
        side.rotate(Matrix.Rotation(rng.uniform(0, math.tau), 3, outward))
        other = outward.cross(side)
        rings, sides, turns = 10, 5, 1.5
        previous = None
        for i in range(rings):
            s = i / (rings - 1)
            angle = s * turns * math.tau
            axis = Vector(point) + outward * (0.001 + s * 0.021 * (0.6 + 0.8 * high))
            ring_centre = axis + (side * math.cos(angle) + other * math.sin(angle)) * radius * 0.75
            thick = radius * 0.62 * (0.55 + 0.45 * math.sin(math.pi * min(1, s * 1.15 + 0.1)))
            radial = (ring_centre - axis).normalized()
            ring = [bm.verts.new(ring_centre + (radial * math.cos(math.tau * j / sides) + outward * math.sin(math.tau * j / sides)) * thick) for j in range(sides)]
            if previous:
                for j in range(sides):
                    f = bm.faces.new((previous[j], previous[(j + 1) % sides], ring[(j + 1) % sides], ring[j]))
                    for l, (u, v) in zip(f.loops, ((j, i - 1), (j + 1, i - 1), (j + 1, i), (j, i))):
                        l[uv].uv = (0.30 + 0.035 * u / sides, 0.62 + 0.10 * v / rings)
            else:
                bm.faces.new(ring[::-1])
            previous = ring
        bm.faces.new(previous)
    print("CURLS", len(placed))
    return mesh_object("Hair_Curly", bm, material("MI_Hair_1"))


def ponytail(marks, box):
    """Original tied-back tail: tapered locks with a tie, animated by three bones."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    root = Vector((0, box[1][1] - 0.006, marks["eye"][2] + 0.052))
    rng = np.random.default_rng(5)
    for k in range(9):
        a = math.tau * k / 8
        spread = 0 if k == 8 else 0.017
        ox, oz = spread * math.cos(a), spread * math.sin(a)
        length = rng.uniform(0.21, 0.27)
        previous = None
        rings, sides = 14, 7
        for i in range(rings):
            s = i / (rings - 1)
            bulge = math.sin(math.pi * min(1, s * 0.9 + 0.08))
            centre = root + Vector((ox * (0.45 + 1.0 * bulge) + 0.004 * math.sin(s * 6 + k),
                                    0.004 + 0.050 * math.sin(min(1, s * 2.2) * math.pi / 2) - 0.016 * s + (oz * 0.5) * bulge,
                                    oz * (1 - s) * 0.5 + 0.012 * math.sin(min(1, s * 3) * math.pi) - length * s ** 1.25))
            thick = 0.0150 * (0.30 + 0.75 * bulge) * (1 - 0.55 * s)
            ring = [bm.verts.new(centre + Vector((math.cos(math.tau * j / sides), math.sin(math.tau * j / sides) * 0.8, 0)) * thick) for j in range(sides)]
            if previous:
                for j in range(sides):
                    f = bm.faces.new((previous[j], previous[(j + 1) % sides], ring[(j + 1) % sides], ring[j]))
                    for l, (u, v) in zip(f.loops, ((j, i - 1), (j + 1, i - 1), (j + 1, i), (j, i))):
                        l[uv].uv = (0.30 + 0.035 * u / sides, 0.62 + 0.10 * v / rings)
            else:
                bm.faces.new(ring[::-1])
            previous = ring
        bm.faces.new(previous)
    return mesh_object("PonyLocks", bm, material("MI_Hair_1")), root


# ------------------------------------------------------------------ original accessories

def collar(bm, neck, k):
    rings, sides = 48, 10
    for radius, tube, height, phase in ((0.104, 0.021, 0.018, 0.0), (0.092, 0.018, 0.046, 1.7)):
        grid = []
        for i in range(rings):
            a = math.tau * i / rings
            fold = 0.0022 * math.sin(a * 7 + phase) + 0.0015 * math.sin(a * 13 + phase)
            front = max(0.0, -math.sin(a))
            row = []
            for j in range(sides):
                t = math.tau * j / sides
                rad = (radius + 0.012 * front) * k + (tube * 0.75 + fold) * math.cos(t)
                z = neck.z + height + (tube + fold) * math.sin(t) - 0.020 * front + 0.005 * math.sin(a * 2 + phase)
                row.append(bm.verts.new((neck.x + rad * math.cos(a), neck.y - 0.006 + rad * math.sin(a), z)))
            grid.append(row)
        for i in range(rings):
            for j in range(sides):
                n, m = (i + 1) % rings, (j + 1) % sides
                bm.faces.new((grid[i][j], grid[n][j], grid[n][m], grid[i][m]))


def tail_path(neck, k, offset, lean, s, length):
    y = neck.y + 0.112 * k + 0.050 * math.sin(min(1, s * 1.6) * math.pi / 2) + 0.004 * math.sin(s * 9)
    return Vector((neck.x + offset + lean * s, y, neck.z - 0.015 - length * s))


def tail(bm, neck, k, offset, lean, length, width, trim=None):
    """Trailing end: a folded band that widens downwards. Returns the faces of its decorated hem."""
    previous, hem = None, []
    steps = 25
    for i in range(steps):
        s = i / (steps - 1)
        c = tail_path(neck, k, offset, lean, s, length)
        half = width * (0.64 + 0.36 * s)
        row = []
        for side in (-1, -0.5, 0, 0.5, 1):
            pleat = 0.010 * math.cos(side * math.pi * 1.5) * (1 - 0.35 * s)
            row.append((c + Vector((side * half, pleat + 0.004, 0.010 * side)), c + Vector((side * half, pleat - 0.003, 0.010 * side))))
        ring = [bm.verts.new(a) for a, _ in row] + [bm.verts.new(b) for _, b in reversed(row)]
        if previous:
            for q in range(len(ring)):
                f = bm.faces.new((previous[q], previous[(q + 1) % len(ring)], ring[(q + 1) % len(ring)], ring[q]))
                if trim and (trim[0] < s <= trim[1] or s > trim[2]):
                    hem.append(f)
        else:
            bm.faces.new(ring)
        previous = ring
    bm.faces.new(previous[::-1])
    return hem


def tail_rig(p, neck, length, bones, top):
    """Collar follows neck and chest; the tail slides along its own chain."""
    blend = np.clip((p[:, 2] - (neck.z - 0.12)) / 0.11, 0, 1)
    t = np.clip((neck.z - 0.03 - p[:, 2]) / (length - 0.015), 0, 1) * len(bones)
    weights = {"neck_01": 0.5 * blend ** 3 * (t <= 0), "spine_03": np.zeros(len(p))}
    remaining = np.ones(len(p)) - weights["neck_01"]
    hold = 1 - smooth(t, 0, 1)
    weights["spine_03"] = remaining * hold
    for i, bone in enumerate(bones):
        upper = smooth(t, i, i + 1)
        lower = smooth(t, i + 1, i + 2) if i + 1 < len(bones) else 0
        weights[bone] = remaining * (upper - lower)
    return weights


def scarf(name, neck, k, tails, trimmed):
    bm = bmesh.new()
    collar(bm, neck, k)
    count = [len(bm.verts)]
    hems = []
    for offset, lean, length, width, bones in tails:
        hems += tail(bm, neck, k, offset, lean, length, width, (0.80, 0.86, 0.93) if trimmed else None)
        count.append(len(bm.verts))
    if trimmed:
        for f in hems:
            f.material_index = 1
    o = mesh_object(name, bm, material("MI_Scarf"), 5)
    if trimmed:
        o.data.materials.append(material("MI_Gold"))
    p = coords(o.data.vertices)
    total = {}
    for i, (offset, lean, length, width, bones) in enumerate(tails):
        mask = np.zeros(len(p))
        mask[count[i] if i else 0:count[i + 1]] = 1
        for bone, w in tail_rig(p, neck, length, bones, neck.z).items():
            total[bone] = total.get(bone, 0) + w * mask
    bind(o, None, total)
    return o


def satchel(hip):
    leather, gold = material("MI_Leather"), material("MI_Gold")
    centre = Vector((hip.x + 0.205, hip.y + 0.035, hip.z - 0.03))
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        taper = 0.88 if v.co.z > 0 else 1
        v.co = Vector((v.co.x * 0.072 * taper, v.co.y * 0.17 * taper, v.co.z * 0.145))
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.018, segments=3, affect="EDGES")
    flap = bmesh.ops.create_cube(bm, size=1)["verts"]
    for v in flap:
        v.co = Vector((v.co.x * 0.080, v.co.y * 0.174, v.co.z * 0.075 + 0.042))
    bmesh.ops.bevel(bm, geom=list({e for v in flap for e in v.link_edges}), offset=0.014, segments=2, affect="EDGES")
    for v in bm.verts:
        v.co += centre
    bag = mesh_object("Satchel", bm, leather)
    bm = bmesh.new()
    x = centre.x + 0.047
    rim = []
    for i in range(8):
        a, r = math.tau * i / 8 + math.pi / 2, 0.030 if i % 2 == 0 else 0.010
        rim.append(bm.verts.new((x, centre.y + r * math.cos(a), centre.z + 0.012 + r * math.sin(a))))
    tip = bm.verts.new((x + 0.010, centre.y, centre.z + 0.012))
    for i in range(8):
        bm.faces.new((rim[i], rim[(i + 1) % 8], tip))
    bm.faces.new(rim)
    bag = join("Satchel", [bag, mesh_object("Emblem", bm, gold)])
    bind(bag, None, {"satchel": np.ones(len(bag.data.vertices))})
    return bag, centre


# ------------------------------------------------------------------ one body

def add_chain(rig, parent, names, points):
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    to_rig = rig.matrix_world.inverted()
    previous = rig.data.edit_bones[parent]
    for i, name in enumerate(names):
        b = rig.data.edit_bones.new(name)
        b.head, b.tail = to_rig @ Vector(points[i]), to_rig @ Vector(points[i + 1])
        b.parent = previous
        previous = b
    bpy.ops.object.mode_set(mode="OBJECT")


def build_body(body, donors):
    spec = BODIES[body]
    rig, rest, meshes = load(find(PARTS % (body, "Ranger_Body")))
    rig.name = "Rig_" + body
    parts = []

    def part(*names):
        result = []
        for n in names:
            if n == "Ranger_Body":
                result += meshes
                continue
            r, own, m = load(find(PARTS % (body, n)))
            bpy.data.objects.remove(r, do_unlink=True)
            result += m
        return result

    def slim(objects):
        for o in objects:
            for block in list(o.data.shape_keys.key_blocks) if o.data.shape_keys else []:
                block.value = 0
        return objects

    r, body_rest, base = load(find(BASE + f"Base Characters/Godot*/Superhero_{body}_FullBody.gltf"))
    bpy.data.objects.remove(r, do_unlink=True)
    for o in base:
        repose(o, body_rest, rest)
    skin = next(o for o in base if "uper" in o.name)
    eyes = next(o for o in base if o.name.startswith("Eyes"))
    brows = next(o for o in base if o.name.startswith("Eyebrows"))
    p, w = coords(skin.data.vertices), weights(skin)
    group = {g.name: g.index for g in skin.vertex_groups}
    neck_weight = w[:, group["Head"]] + w[:, group["neck_01"]]
    neck = rest["neck_01"].translation

    head = keep(skin, neck_weight > 0.35, "Skin_Head")
    chest = keep(skin, (abs(p[:, 0]) < 0.085) & (p[:, 2] > neck.z - np.where(p[:, 1] < neck.y, 0.066, 0.03)) & (neck_weight < 0.95) & (p[:, 2] < neck.z + 0.06), "Skin_Chest")
    inflate(chest, -0.004)
    hands = keep(skin, abs(p[:, 0]) > spec["wrist"] - 0.02, "Skin_Hands")
    arms = keep(skin, (abs(p[:, 0]) > spec["sleeve"] - 0.03) & (abs(p[:, 0]) < spec["wrist"] + 0.03), "Skin_Forearms")
    feet = keep(skin, p[:, 2] < 0.49, "Skin_Feet")
    for o in (head, chest, hands, arms, feet):
        use(o, "MI_Skin_" + body)
    eyes.name = eyes.data.name = "Eyes"
    use(eyes, "MI_Eyes")
    brows.name = brows.data.name = "Brows"
    use(brows, "MI_Hair_2" if body == "Female" else "MI_Hair_1")
    refine_surface(head)
    marks = landmarks(head, eyes)
    define_face_planes(head, marks)
    paint_marks(body, head, marks)
    parts += [head, chest, hands, arms, feet, eyes, brows]

    # Garments. The half gloves sewn to the ranger sleeves become a piece of their own.
    sleeves = part("Ranger_Arms")[0]
    ap = coords(sleeves.data.vertices)
    gloves = keep(sleeves, abs(ap[:, 0]) > spec["wrist"] - 0.012, "Gloves")
    inflate(gloves, 0.0025)
    sleeves_only = keep(sleeves, abs(ap[:, 0]) < spec["wrist"] + 0.012, "ApprenticeSleeves")
    bpy.data.objects.remove(sleeves, do_unlink=True)
    belts = part("Ranger_Body_Belts")[0]
    belt = travel_belt(belts)
    bpy.data.objects.remove(belts, do_unlink=True)
    tunic = join("Apprentice_Torso", part("Ranger_Body") + [belt, sleeves_only])
    tailor_travel_tunic(tunic, rest)
    parts.append(tunic)
    parts.append(join("Gloves", part("Ranger_Arms_Bracer") + [gloves]))
    # Two lighter styles cut from the same gloves: the fingerless mitts alone, or the bracers alone.
    gp = coords(parts[-1].data.vertices)
    parts.append(keep(parts[-1], abs(gp[:, 0]) > spec["wrist"] - 0.012, "Gloves_Mitts"))
    parts.append(keep(parts[-2], abs(gp[:, 0]) < spec["wrist"] + 0.012, "Gloves_Bracers"))
    parts.append(join("Apprentice_Legs", part("Ranger_Legs")))
    boots = part("Ranger_Feet_Boots")
    for boot in boots:
        refine_boot_toes(boot)
    parts.append(join("Apprentice_Feet", boots + part("Ranger_" + spec["kneepads"])))
    parts.append(join("Hood", part("Ranger_Head_Hood")))
    inflate(parts[-1], 0.009)
    artisan = part("Peasant_Arms")[0]
    if body == "Female":
        ap = coords(artisan.data.vertices)
        cut = keep(artisan, abs(ap[:, 0]) < spec["sleeve"] + 0.015, "ArtisanSleeves")
        bpy.data.objects.remove(artisan, do_unlink=True)
        artisan = cut
    parts.append(join("Artisan_Torso", part("Peasant_Body") + [artisan]))
    parts.append(join("Artisan_Legs", part("Peasant_Legs")))
    parts.append(join("Artisan_Feet", part("Peasant_Feet")))
    for o in parts[7:]:
        use(o, "MI_Peasant" if o.name.startswith("Artisan") else "MI_Ranger")
    slim(parts)

    # Hair: each style is fitted from the head it was drawn for.
    box = head_box(head, marks)
    donors[body] = box
    styles = {}

    def style(source, name, owner):
        r, own, m = load(find(BASE + f"Hairstyles/Rigged to Head Bone/glTF*/{source}.gltf"))
        bpy.data.objects.remove(r, do_unlink=True)
        o = m[0]
        repose(o, own, DONOR_REST[owner])
        if owner != body:
            fit(o, DONOR_BOX[owner], box)
        o.name = o.data.name = name
        use(o, "MI_Hair_2" if source in ("Hair_Long", "Hair_Buns") else "MI_Hair_1")
        styles[name] = o
        return o

    style("Hair_Buzzed" if body == "Male" else "Hair_BuzzedFemale", "Hair_Shaved", body)
    inflate(styles["Hair_Shaved"], 0.0022)
    refine_surface(style("Hair_SimpleParted", "Hair_Short", "Male"))
    style("Hair_Long", "Hair_Medium", "Female")
    style("Hair_Buns", "Hair_Buns", "Female")
    beard = style("Hair_Beard", "Beard", "Male")
    wavy = derive(styles["Hair_Medium"], "Hair_Wavy")
    lengthen(wavy, marks, 1.45, 0.0075)
    long_hair = derive(styles["Hair_Medium"], "Hair_Long")
    lengthen(long_hair, marks, 2.35, 0.0015)
    curly = join("Hair_Curly", [derive(styles["Hair_Shaved"], "CurlyCap"), curls(styles["Hair_Shaved"], marks)])
    locks, root = ponytail(marks, box)
    pony_base = derive(styles["Hair_Short"], "PonyBase")
    n_base = len(pony_base.data.vertices)
    tied = join("Hair_Ponytail", [pony_base, locks])
    chain = ["hair_01", "hair_02", "hair_03"]
    for o in list(styles.values()) + [curly]:
        bind(o, None, {"Head": np.ones(len(o.data.vertices))})
    for o in (wavy, long_hair):
        q = coords(o.data.vertices)
        back = smooth(q[:, 1], marks["eye"][1] + 0.05, marks["eye"][1] + 0.11)
        t = tail_weights(q, marks["eye"][2] - 0.05, chain)
        moving = {b: v * back for b, v in t.items() if b != "Head"}
        moving["Head"] = 1 - sum(moving.values())
        bind(o, None, moving)
    q = coords(tied.data.vertices)
    t = tail_weights(q, root.z - 0.01, chain)
    tail_only = np.arange(len(q)) >= n_base
    moving = {b: v * tail_only for b, v in t.items() if b != "Head"}
    moving["Head"] = 1 - sum(moving.values())
    bind(tied, None, moving)
    parts += list(styles.values()) + [curly, wavy, long_hair, tied]

    for o in (head, brows, beard):
        add_faces(o, marks)
        add_features(o, marks)
    add_brows(brows, marks)
    add_brow_shapes(brows, marks)
    add_expressions(head, marks)
    add_expressions(brows, marks, lashes_only=True)
    add_expressions(beard, marks)

    # Beard styles cut from the licensed beard, keeping its shapes and weights.
    bq = coords(beard.data.vertices)
    mouth = (marks["nose"][2] + marks["chin"][2]) / 2
    goatee = keep(beard, (abs(bq[:, 0]) < 0.03) & (bq[:, 2] < mouth + 0.003), "Beard_Goatee")
    moustache = keep(beard, (bq[:, 2] > mouth - 0.003) & (bq[:, 2] < marks["nose"][2] - 0.006) & (abs(bq[:, 0]) < 0.042), "Beard_Moustache")
    stubble = keep(beard, np.ones(len(bq), dtype=bool), "Beard_Stubble")
    inflate(stubble, -0.0058)
    parts += [goatee, moustache, stubble]

    # Original accessories, with their own bones.
    k = spec["scarf"]
    one = [(0.035, 0.02, 0.36, 0.064, ["scarf_l_01", "scarf_l_02", "scarf_l_03"])]
    two = [(0.050, 0.03, 0.50, 0.050, ["scarf_l_01", "scarf_l_02", "scarf_l_03"]), (-0.050, -0.03, 0.40, 0.050, ["scarf_r_01", "scarf_r_02", "scarf_r_03"])]
    parts.append(scarf("Scarf_Traveler", neck, k, one, False))
    parts.append(scarf("Scarf_Brumeval", neck, k, two, True))
    bag, bag_centre = satchel(rest["pelvis"].translation + Vector((0 if body == "Male" else -0.018, 0, 0)))
    parts.append(bag)

    for side, offset, lean in (("l", 0.04, 0.025), ("r", -0.05, -0.03)):
        points = [tail_path(neck, k, offset, lean, s, 0.42) for s in (0.02, 0.33, 0.66, 1.0)]
        add_chain(rig, "spine_03", [f"scarf_{side}_0{i}" for i in (1, 2, 3)], points)
    hair_top = marks["eye"][2] + 0.03
    add_chain(rig, "Head", chain, [(0, box[1][1] + 0.02, hair_top), (0, box[1][1] + 0.03, hair_top - 0.09), (0, box[1][1] + 0.03, hair_top - 0.18), (0, box[1][1] + 0.03, hair_top - 0.27)])
    add_chain(rig, "pelvis", ["satchel"], [bag_centre + Vector((-0.02, 0, 0.10)), bag_centre + Vector((0, 0, -0.07))])

    for o in parts:
        o.parent = rig
        o.matrix_world = Matrix.Identity(4)
        o.modifiers.new("Armature", "ARMATURE").object = rig
        print("PART", body, o.name, len(o.data.vertices), [s.material.name for s in o.material_slots], [b.name for b in o.data.shape_keys.key_blocks] if o.data.shape_keys else "")
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o not in parts:
            bpy.data.objects.remove(o, do_unlink=True)
    return rig, parts


def donor_rests():
    """Skull size and shared rest pose of both bodies, needed to fit a hairstyle across them."""
    for body in BODIES:
        rig, rest, meshes = load(find(PARTS % (body, "Ranger_Body")))
        r, own, base = load(find(BASE + f"Base Characters/Godot*/Superhero_{body}_FullBody.gltf"))
        for o in base:
            repose(o, own, rest)
        skin = next(o for o in base if "uper" in o.name)
        eyes = next(o for o in base if o.name.startswith("Eyes"))
        w = weights(skin)
        group = {g.name: g.index for g in skin.vertex_groups}
        head = keep(skin, w[:, group["Head"]] + w[:, group["neck_01"]] > 0.35, "tmp")
        DONOR_REST[body], DONOR_BOX[body] = rest, head_box(head, landmarks(head, eyes))
        for o in list(bpy.data.objects):
            bpy.data.objects.remove(o, do_unlink=True)


DONOR_REST, DONOR_BOX = {}, {}


# ------------------------------------------------------------------ preview

def wire_materials():
    look = {
        "MI_Ranger": ("T_Ranger", (0.33, 0.57, 1.0), (0.62, 0.40, 0.25)), "MI_Peasant": ("T_Peasant", (0.80, 0.76, 0.62), (0.60, 0.40, 0.24)),
        "MI_Scarf": ("T_Scarf", (0.80, 0.36, 0.18), None), "MI_Skin_Male": ("T_Skin_Male", None, None), "MI_Skin_Female": ("T_Skin_Female", None, None),
        "MI_Hair_1": ("T_Hair_1", None, None), "MI_Hair_2": ("T_Hair_2", None, None), "MI_Eyes": ("T_Eye", (0.45, 0.6, 0.35), None)}
    flat = {"MI_Leather": (0.195, 0.078, 0.031), "MI_Gold": (0.69, 0.42, 0.10)}
    for m in bpy.data.materials:
        if not m.use_nodes:
            m.use_nodes = True
        tree = m.node_tree
        s = next((n for n in tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if s is None:
            continue
        s.inputs["Roughness"].default_value = 0.8
        if m.name in flat:
            s.inputs["Base Color"].default_value = (*flat[m.name], 1)
        if m.name not in look:
            continue
        stem, a, b = look[m.name]
        colour = tree.nodes.new("ShaderNodeTexImage")
        colour.image = TEXTURES[stem + "_BaseColor"]
        out = colour.outputs[0]

        def multiply(value, channel, tint):
            mix = tree.nodes.new("ShaderNodeMix")
            mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
            tree.links.new(value, mix.inputs[6])
            mix.inputs[7].default_value = (*[c ** 2.2 for c in tint], 1)
            if channel is None:
                mix.inputs[0].default_value = 1
            else:
                tree.links.new(channel, mix.inputs[0])
            mix.clamp_result = False
            return mix.outputs[2]
        if stem in ("T_Ranger", "T_Peasant", "T_Eye"):
            mask = tree.nodes.new("ShaderNodeTexImage")
            mask.image = TEXTURES[stem + "_Mask"]
            split = tree.nodes.new("ShaderNodeSeparateColor")
            tree.links.new(mask.outputs[0], split.inputs[0])
            out = multiply(out, split.outputs[0], a)
            if b:
                out = multiply(out, split.outputs[1], b)
        elif stem.startswith("T_Skin"):
            out = multiply(out, None, (0.86 * 1.37, 0.60 * 1.37, 0.45 * 1.37))
        elif stem.startswith("T_Hair"):
            out = multiply(out, None, (0.42, 0.27, 0.19))
        elif a:
            out = multiply(out, None, a)
        tree.links.new(out, s.inputs["Base Color"])


def preview(body, parts):
    wire_materials()
    sc = bpy.context.scene
    if sc.camera is None:
        sc.world = bpy.data.worlds.new("w")
        sc.world.use_nodes = True
        sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.75, 1)
        sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
        sun.data.energy, sun.rotation_euler = 3, (0.9, 0, 0.6)
        cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
        sc.collection.objects.link(sun)
        sc.collection.objects.link(cam)
        sc.camera = cam
        sc.render.engine = "BLENDER_EEVEE"
        sc.view_settings.view_transform = "Standard"
    cam = sc.camera
    cam.data.type = "ORTHO"
    skin = {"Skin_Head", "Skin_Hands", "Eyes", "Brows"}
    apprentice = skin | {"Apprentice_Torso", "Apprentice_Legs", "Apprentice_Feet", "Gloves", "Scarf_Traveler", "Satchel"}
    artisan = skin | {"Skin_Chest", "Skin_Forearms", "Artisan_Torso", "Artisan_Legs", "Artisan_Feet"}

    def shot(name, visible, position, yaw, scale, size, keys=None):
        for o in parts:
            o.hide_render = o.name.split(".")[0] not in visible
            for block in (o.data.shape_keys.key_blocks[1:] if o.data.shape_keys else []):
                block.value = (keys or {}).get(block.name, 0)
        cam.location, cam.rotation_euler = position, (math.pi / 2, 0, yaw)
        cam.data.ortho_scale = scale
        sc.render.resolution_x, sc.render.resolution_y = size
        sc.render.filepath = f"{PREVIEW}/{body}_{name}.png"
        bpy.ops.render.render(write_still=True)

    full, face = (500, 1000), (400, 400)
    shot("a_front", apprentice | {"Hair_Short"}, (0, -4, 0.95), 0, 2.0, (1000, 1000))
    shot("a_back", apprentice | {"Hair_Short"}, (0, 4, 0.95), math.pi, 2.0, (1000, 1000))
    shot("b_front", artisan | {"Hair_Medium"}, (0, -4, 0.95), 0, 2.0, (1000, 1000))
    shot("c_back", apprentice - {"Scarf_Traveler", "Gloves"} | {"Scarf_Brumeval", "Hood"}, (2.8, 2.8, 1.1), math.pi * 0.75, 2.0, (1000, 1000))
    z = 1.68 if body == "Male" else 1.62
    for i, h in enumerate(("Hair_Shaved", "Hair_Short", "Hair_Medium", "Hair_Wavy", "Hair_Long", "Hair_Curly", "Hair_Ponytail", "Hair_Buns")):
        extra = {"Skin_Chest", "Apprentice_Torso"}
        shot(f"h{i}f", skin | extra | {h} | ({"Beard"} if i in (0, 3) else set()), (-2.2, -3.2, z), -0.6, 0.55, face)
        shot(f"h{i}b", skin | extra | {h}, (2.2, 3.2, z), math.pi - 0.6, 0.55, face)
    for i, f in enumerate(("",) + FACES):
        shot(f"f{i}", skin | {"Hair_Shaved", "Apprentice_Torso"}, (-1.2, -3.6, z), -0.32, 0.34, face, {"Face_" + f: 1, ("Brow_Thick" if i == 2 else "Brow_Thin" if i == 4 else ""): 1})


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.scale_length = 1
    build_textures()
    donor_rests()
    for body in BODIES:
        rig, parts = build_body(body, {})
        bpy.ops.object.select_all(action="DESELECT")
        for o in parts + [rig]:
            o.select_set(True)
        # Materials are assigned in Unity; only their names travel.
        bpy.ops.export_scene.fbx(filepath=f"{OUT}/Body_{body}.fbx", use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
                                 bake_anim=False, apply_scale_options="FBX_SCALE_ALL", use_tspace=True, mesh_smooth_type="FACE")
        if PREVIEW != "-":
            preview(body, parts)
        for o in parts + [rig]:
            bpy.data.objects.remove(o, do_unlink=True)


main()
