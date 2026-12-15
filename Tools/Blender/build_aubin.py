# Aubin V2 (phase 2.8.3C): the protagonist as a realistic, modular humanoid, built with MPFB2 (MakeHuman for Blender).
#   BLENDER_USER_RESOURCES=<profile with the MPFB extension, makehuman_system_assets and the CC0 clothing packs> \
#   blender -b --python Tools/Blender/build_aubin.py -- <output folder>
#
# Art direction (Documentation/AUBIN_V2.md): about 28, 1.83 m, athletic natural build, warm medium-brown skin,
# dark slightly wavy hair; ivory linen, indigo wool tunic to mid-thigh with side slits, lowered hood, ivory scarf with
# two antique-gold bands, aged leather belt with a pouch, leather wrist wraps, slate trousers, dark brown boots.
# MPFB assets and the clothing packs are CC0; the tunic skirt, hood, scarf, pouch, belt and wraps are modelled here
# on the measured body, each skinned to the same skeleton, each a separate mesh (modular, recolourable).
# Writes Aubin.fbx (A-pose, humanoid "game_engine" rig) and review renders (front, back, side, face).
import importlib, math, os, sys
import bmesh
import bpy
from mathutils import Vector

OUT = sys.argv[-1]
HEIGHT = 1.83
SECTORS = 48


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


# ------------------------------------------------------------ body

def macros(height):
    m = TargetService.get_default_macro_info_dict()
    m.update({"gender": 1.0, "age": 0.53, "muscle": 0.66, "weight": 0.5, "height": height, "proportions": 0.75})
    m["race"] = {"african": 0.45, "caucasian": 0.45, "asian": 0.10}
    return m


def stature(human):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    mesh = human.evaluated_get(depsgraph).to_mesh()
    zs = [(human.matrix_world @ v.co).z for v in mesh.vertices]
    human.evaluated_get(depsgraph).to_mesh_clear()
    return max(zs) - min(zs)


def make_human():
    """Bisects the height macro until the body measures 1.83 m."""
    low, high = 0.3, 1.0
    human = None
    for _ in range(7):
        middle = (low + high) / 2
        bpy.ops.wm.read_factory_settings(use_empty=True)
        human = HumanService.create_human(macro_detail_dict=macros(middle))
        if stature(human) < HEIGHT:
            low = middle
        else:
            high = middle
    bpy.ops.wm.read_factory_settings(use_empty=True)
    human = HumanService.create_human(macro_detail_dict=macros((low + high) / 2))
    print("AUBIN stature", round(stature(human), 3), "m")
    return human


def dress(human):
    skin = AssetService.find_asset_absolute_path("young_caucasian_male2.mhmat", asset_subdir="skins")
    HumanService.set_character_skin(skin, human, skin_type="GAMEENGINE")
    HumanService.add_builtin_rig(human, "game_engine")
    for subdir, name, kind in (("eyes", "low-poly.mhclo", "Eyes"), ("eyebrows", "eyebrow001.mhclo", "Eyebrows"),
                               ("eyelashes", "eyelashes01.mhclo", "Eyelashes"), ("teeth", "teeth_base.mhclo", "Teeth"),
                               ("tongue", "tongue01.mhclo", "Tongue"), ("hair", "short02.mhclo", "Hair")):
        HumanService.add_mhclo_asset(AssetService.find_asset_absolute_path(name, asset_subdir=subdir), human, asset_type=kind, material_type="GAMEENGINE")
    for item in ("toigo_fisherman_sweater", "toigo_wool_pants", "culturalibre_hero_boots_2"):
        HumanService.add_mhclo_asset(AssetService.find_asset_absolute_path(item + ".mhclo", asset_subdir="clothes"), human, asset_type="Clothes", material_type="GAMEENGINE")


# ------------------------------------------------------------ measuring

def points(obj):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    mesh = obj.evaluated_get(depsgraph).to_mesh()
    result = [obj.matrix_world @ v.co for v in mesh.vertices]
    obj.evaluated_get(depsgraph).to_mesh_clear()
    return result


def human_body():
    return next(o for o in bpy.data.objects if o.name == "Human")


def garment(word):
    return next((o for o in bpy.data.objects if o.type == "MESH" and word in o.name.lower() and not o.name.endswith("_export")), None)


def rig():
    return next(o for o in bpy.data.objects if o.type == "ARMATURE")


def bone(name):
    r = rig()
    b = r.pose.bones[name]
    return r.matrix_world @ b.head, r.matrix_world @ b.tail


def profile(cloud, centre, axis, at, band, fallback, reach=0.45):
    """Largest distance from the axis, per sector, of the points within `band` of the plane at `at` along `axis`
    and within `reach` of the axis (a slice through a forearm must not catch the torso or the legs)."""
    u = axis.orthogonal().normalized()
    v = axis.cross(u).normalized()
    radius = {}
    for p in cloud:
        d = p - centre
        if abs(d.dot(axis) - at) > band:
            continue
        flat = d - axis * d.dot(axis)
        if flat.length > reach:
            continue
        s = round(math.atan2(flat.dot(v), flat.dot(u)) / (math.tau / SECTORS)) % SECTORS
        radius[s] = max(radius.get(s, 0.0), flat.length)
    mean = sum(radius.values()) / len(radius) if radius else fallback
    raw = [max(radius.get(s, mean), mean * 0.8) for s in range(SECTORS)]
    # A light circular average: cloth spans the hollows between bumps instead of copying every one of them.
    smooth = [sum(raw[(s + k) % SECTORS] for k in range(-2, 3)) / 5 for s in range(SECTORS)]
    return [max(a, b) for a, b in zip(raw, smooth)], u, v


# ------------------------------------------------------------ modelled pieces

class Piece:
    """A skinned mesh of rings around an axis, with its own material, parented to the rig like MPFB's clothes."""

    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.weights = {}

    def ring(self, centre, axis, u, v, radii, offset, along, sectors=SECTORS):
        verts = []
        for s in range(sectors):
            a = s * math.tau / sectors
            r = radii[s % len(radii)] + offset
            verts.append(self.bm.verts.new(centre + axis * along + (u * math.cos(a) + v * math.sin(a)) * r))
        return verts

    def bridge(self, lower, upper, v0, v1, skip=lambda s: False):
        n = len(lower)
        for s in range(n):
            if skip(s):
                continue
            f = self.bm.faces.new((lower[s], lower[(s + 1) % n], upper[(s + 1) % n], upper[s]))
            for loop, (uu, vv) in zip(f.loops, ((s / n, v0), ((s + 1) / n, v0), ((s + 1) / n, v1), (s / n, v1))):
                loop[self.uv].uv = (uu, vv)

    def weigh(self, verts, groups):
        for vert in verts:
            self.weights[vert] = groups(vert.co) if callable(groups) else groups

    def finish(self, borrow=None):
        """borrow: garments or the body whose skin weights the piece copies from the nearest points beneath it, so
        that it moves with what it lies on (a hood on a stiff spine bone was pierced by the knit as the back bent)."""
        # Every face looks away from the piece's middle: the game's cloth shader culls back faces (in Blender's
        # renders both sides showed, which hid a skirt seen only from inside).
        middle = sum((v.co for v in self.bm.verts), Vector()) / max(1, len(self.bm.verts))
        self.bm.normal_update()
        for face in self.bm.faces:
            if face.normal.dot(face.calc_center_median() - middle) < 0:
                face.normal_flip()
        mesh = bpy.data.meshes.new(self.name)
        index = {v: i for i, v in enumerate(self.bm.verts)}
        weights = {index[v]: w for v, w in self.weights.items()}
        self.bm.normal_update()
        self.bm.to_mesh(mesh)
        mesh.materials.append(bpy.data.materials.new("Human." + self.name))
        obj = bpy.data.objects.new("Human." + self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        r = rig()
        obj.parent = r
        if borrow:
            weights = borrowed(mesh, borrow)
        for i, groups in weights.items():
            for name, w in groups.items():
                group = obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)
                group.add([i], w, "REPLACE")
        obj.modifiers.new("Armature", "ARMATURE").object = r
        for poly in mesh.polygons:
            poly.use_smooth = True
        return obj


def borrowed(mesh, sources, k=6):
    """Skin weights of each vertex as the distance-weighted mix of the k nearest source vertices (rest pose)."""
    from mathutils.kdtree import KDTree
    # Positions and weights both from the evaluated mesh: the body's mask modifier drops its helper geometry, so
    # its evaluated vertex indices no longer match the original mesh's.
    bones = set(rig().data.bones.keys())
    cloud, owners = [], []
    depsgraph = bpy.context.evaluated_depsgraph_get()
    for obj in sources:
        evaluated = obj.evaluated_get(depsgraph)
        data = evaluated.to_mesh()
        for v in data.vertices:
            cloud.append(obj.matrix_world @ v.co)
            owners.append({obj.vertex_groups[g.group].name: g.weight for g in v.groups
                           if g.group < len(obj.vertex_groups) and obj.vertex_groups[g.group].name in bones})
        evaluated.to_mesh_clear()
    tree = KDTree(len(cloud))
    for i, p in enumerate(cloud):
        tree.insert(p, i)
    tree.balance()
    result = {}
    for v in mesh.vertices:
        mix = {}
        found = tree.find_n(v.co, k)
        total = 0.0
        for _, index, distance in found:
            w = 1.0 / max(distance, 0.004)
            total += w
            for name, weight in owners[index].items():
                mix[name] = mix.get(name, 0.0) + weight * w
        strong = {n: w / total for n, w in mix.items() if w / total > 0.02}
        norm = sum(strong.values()) or 1.0
        result[v.index] = {n: w / norm for n, w in strong.items()}
    return result


def tunic_skirt_and_belt():
    """The tunic continues below the knit hem to mid-thigh, open at both sides; a belt and pouch cover the seam."""
    sweater, pants = garment("sweater"), garment("pants")
    shirt, legs = points(sweater), points(pants)
    up = Vector((0, 0, 1))
    band = [p for p in shirt if p.z < min(q.z for q in shirt) + 0.04]
    hem = sum(p.z for p in band) / len(band)
    centre = sum(band, Vector()) / len(band)
    centre.z = 0.0
    thigh_head, knee = bone("thigh_l")[0], bone("calf_l")[0]
    bottom = thigh_head.z - (thigh_head.z - knee.z) * 0.55          # mid-thigh
    rows = [hem + 0.03, hem - 0.04] + [hem - 0.04 - (hem - 0.04 - bottom) * k / 3 for k in (1, 2, 3)]
    skirt = Piece("tunic_skirt")
    rings = []
    for i, z in enumerate(rows):
        radii, u, v = profile(shirt + legs, centre, up, z, 0.03, 0.18)
        flare = 0.012 + 0.018 * i                                   # a little fuller towards the hem
        ring = skirt.ring(centre, up, Vector((1, 0, 0)), Vector((0, 1, 0)), radii, flare, z)
        rings.append(ring)
        def groups(co, row=i):
            side = max(-1.0, min(1.0, (co.x - centre.x) / 0.12))     # +x is the character's left in MPFB
            left = (side + 1) / 2
            down = min(1.0, row / 3.0)
            return {"pelvis": 1 - down * 0.9, "thigh_l": down * 0.9 * left, "thigh_r": down * 0.9 * (1 - left)}
        skirt.weigh(ring, groups)
    # Side slits from just below the belt: the legs pass through them when walking and climbing.
    def slit(s):
        a = s * 360.0 / SECTORS
        return min(abs(a - 0), abs(a - 180), abs(a - 360)) < 14
    for i in range(len(rings) - 1):
        skirt.bridge(rings[i], rings[i + 1], 1 - i / 4, 1 - (i + 1) / 4, skip=slit if i >= 1 else (lambda s: False))
    skirt.finish()

    # Pull the trousers' waistband in under the tunic.
    for v in pants.data.vertices:
        w = pants.matrix_world @ v.co
        if w.z > hem - 0.045:
            inward = Vector((centre.x - w.x, centre.y - w.y, 0))
            if inward.length > 1e-4:
                w += inward.normalized() * min(0.018, inward.length * 0.12)
                v.co = pants.matrix_world.inverted() @ w

    belt = Piece("belt")
    radii, _, _ = profile(shirt + legs, centre, up, hem, 0.04, 0.18)
    lower = belt.ring(centre, up, Vector((1, 0, 0)), Vector((0, 1, 0)), radii, 0.03, hem - 0.035)
    upper = belt.ring(centre, up, Vector((1, 0, 0)), Vector((0, 1, 0)), radii, 0.03, hem + 0.02)
    belt.bridge(lower, upper, 0, 1)
    belt.finish(borrow=[garment("sweater"), garment("pants")])

    # The pouch hangs from the belt on the left hip (+x).
    pouch = Piece("pouch")
    s_left = 0
    hip = centre + Vector((radii[s_left] + 0.045, -0.02, hem - 0.075))
    size = Vector((0.03, 0.065, 0.06))
    corners = [pouch.bm.verts.new(hip + Vector((sx * size.x, sy * size.y, sz * size.z))) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    for face in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
        pouch.bm.faces.new([corners[i] for i in face])
    pouch.finish(borrow=[garment("pants")])
    return hem


def scarf_and_hood():
    """An ivory scarf wound once round the neck with two antique-gold bands, and the indigo hood lowered: bunched
    behind the neck and hanging over the upper back, open over the chest."""
    shirt, body = points(garment("sweater")), points(next(o for o in bpy.data.objects if o.name == "Human"))
    neck_base = bone("neck_01")[0]
    up = Vector((0, 0, 1))
    centre = Vector((neck_base.x, neck_base.y, 0))
    X, Y = Vector((1, 0, 0)), Vector((0, 1, 0))
    scarf, trim = Piece("scarf"), Piece("scarf_trim")
    levels = ((neck_base.z - 0.035, 0.13, 0.03), (neck_base.z + 0.0, 0.1, 0.034), (neck_base.z + 0.035, 0.085, 0.022))
    rings, shells = [], []
    for z, reach, out in levels:
        radii, _, _ = profile(body + shirt, centre, up, z, 0.012, 0.07, reach=reach)
        shells.append([r + out for r in radii])
        rings.append(scarf.ring(centre, up, X, Y, radii, out, z))
    for i in range(2):
        scarf.bridge(rings[i], rings[i + 1], i / 2, (i + 1) / 2)
    scarf.weigh(rings[0], {"spine_03": 0.6, "neck_01": 0.4})
    scarf.weigh(rings[1] + rings[2], {"neck_01": 1.0})
    # Two embroidered bands, lying on the linen halfway up each turn, a hair proud of it.
    for k in range(2):
        z = (levels[k][0] + levels[k + 1][0]) / 2
        radii = [(a + b) / 2 + 0.003 for a, b in zip(shells[k], shells[k + 1])]
        lower = trim.ring(centre, up, X, Y, radii, 0.0, z - 0.004)
        upper = trim.ring(centre, up, X, Y, radii, 0.0, z + 0.004)
        trim.bridge(lower, upper, 0, 1)
    trim.finish(borrow=[human_body()])
    # One end hangs over the front left of the chest, following the chest's slope.
    chest = [p for p in body if p.x > neck_base.x + 0.03 and p.x < neck_base.x + 0.09 and p.z < neck_base.z - 0.02 and p.z > neck_base.z - 0.28]
    tail = []
    for t in range(3):
        z = neck_base.z - 0.025 - 0.07 * t
        front = min((p.y for p in chest if abs(p.z - z) < 0.02), default=neck_base.y - 0.12)
        taper = 0.006 * t
        for dx in (0.03 + taper, 0.08 - taper):
            tail.append(scarf.bm.verts.new(Vector((neck_base.x + dx, front - 0.02, z))))
    for t in range(2):
        a, b, c, d = tail[2 * t], tail[2 * t + 1], tail[2 * t + 3], tail[2 * t + 2]
        f = scarf.bm.faces.new((a, b, c, d))
        for loop, uv in zip(f.loops, ((0, t / 2), (1, t / 2), (1, (t + 1) / 2), (0, (t + 1) / 2))):
            loop[scarf.uv].uv = uv
    scarf.finish(borrow=[human_body(), garment("sweater")])

    hood = Piece("hood")
    levels = ((-0.2, 0.035, True), (-0.11, 0.04, False), (-0.055, 0.05, False), (-0.01, 0.042, False))
    rings = []
    for k, (dz, out, back_only) in enumerate(levels):
        z = neck_base.z + dz
        radii, _, _ = profile(body + shirt, centre, up, z, 0.02, 0.1, reach=0.2 if dz < -0.1 else 0.16)
        ring = []
        for s in range(SECTORS):
            a = s * math.tau / SECTORS
            back = max(0.0, math.sin(a))                              # +y is the back in MPFB
            bunch = 0.05 * back * (1.0 if 0 < k < 3 else 0.4)           # the folded cowl is thickest behind the neck
            point = centre + up * z + Vector((math.cos(a), math.sin(a), 0)) * (radii[s] + out + bunch)
            if k == 0:                                                  # the lowered hood narrows to its point
                point.x = centre.x + (point.x - centre.x) * 0.55
            ring.append(hood.bm.verts.new(point))
        rings.append(ring)
    def open_front(s):
        return 215 < s * 360.0 / SECTORS < 325
    def lower_flap(s):
        return open_front(s) or math.sin(s * math.tau / SECTORS) < 0.45
    for i in range(3):
        hood.bridge(rings[i], rings[i + 1], i / 3, (i + 1) / 3, skip=lower_flap if i == 0 else open_front)
    hood.finish(borrow=[garment("sweater")])


def tuck_trousers():
    """Mid-calf boots worn over the trousers: below the boot tops the trousers are drawn in, inside the shafts."""
    pants, boots = garment("pants"), garment("boot")
    top = max(p.z for p in points(boots))
    inverse = pants.matrix_world.inverted()
    for v in pants.data.vertices:
        w = pants.matrix_world @ v.co
        t = max(0.0, min(1.0, (top + 0.02 - w.z) / 0.05))
        if t <= 0:
            continue
        side = "l" if w.x > 0 else "r"
        knee, ankle = bone("calf_" + side)[0], bone("foot_" + side)[0]
        axis = (ankle - knee).normalized()
        on = knee + axis * (w - knee).dot(axis)
        radial = w - on
        v.co = inverse @ (on + radial * (1 - 0.3 * t))


def beard_mask(human, size=1024):
    """A short, kept beard and moustache as a mask in the body's UV space (R channel). In Unity it is the skin's
    _MarkMap: the beard colour is _MarkTint, its density _MarkWeights.x, both player choices."""
    import numpy as np
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = human.evaluated_get(depsgraph)
    mesh = evaluated.to_mesh()                                   # shape keys applied, helper geometry masked out
    world = human.matrix_world
    co = [world @ v.co for v in mesh.vertices]
    head = [c for c in co if c.z > bone("head")[0].z - 0.06]
    top = max(c.z for c in head)
    face = [c for c in head if c.z < top - 0.06]
    nose = min(face, key=lambda c: c.y)
    mid_x = nose.x
    mouth, chin, eyes = nose.z - 0.034, nose.z - 0.078, nose.z + 0.042
    ear_y = bone("head")[0].y - 0.005
    def smooth(e0, e1, x):
        t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
        return t * t * (3 - 2 * t)
    weight = []
    for c in co:
        if c.z > eyes or c.z < chin - 0.06 or c.y > ear_y + 0.02:
            weight.append(0.0)
            continue
        x = abs(c.x - mid_x)
        # Upper edge: under the nose in the middle, then rising along the cheek to the sideburn in front of the ear.
        upper = nose.z - 0.012 + max(0.0, x - 0.025) * 0.45
        upper += smooth(ear_y - 0.035, ear_y - 0.012, c.y) * 0.03          # the sideburn climbs only beside the ear
        w = smooth(upper + 0.006, upper - 0.006, c.z)
        w *= smooth(ear_y + 0.02, ear_y - 0.005, c.y)                       # stops in front of the ear
        lips = smooth(0.03, 0.022, x) * smooth(0.0095, 0.004, abs(c.z - mouth))
        w *= 1 - lips
        under = smooth(chin - 0.05, chin - 0.02, c.z)                       # fades down the throat
        w *= under
        weight.append(w)
    uv = mesh.uv_layers.active.data
    image = np.zeros((size, size), dtype=np.float32)
    for poly in mesh.polygons:
        ws = [weight[mesh.loops[i].vertex_index] for i in poly.loop_indices]
        if max(ws) <= 0:
            continue
        uvs = [uv[i].uv * size for i in poly.loop_indices]
        for a, b, c in ((0, k, k + 1) for k in range(1, len(uvs) - 1)):
            (x0, y0), (x1, y1), (x2, y2) = uvs[a], uvs[b], uvs[c]
            area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
            if abs(area) < 1e-9:
                continue
            lo_x, hi_x = int(max(0, min(x0, x1, x2) - 1)), int(min(size - 1, max(x0, x1, x2) + 1))
            lo_y, hi_y = int(max(0, min(y0, y1, y2) - 1)), int(min(size - 1, max(y0, y1, y2) + 1))
            gx, gy = np.meshgrid(np.arange(lo_x, hi_x + 1) + 0.5, np.arange(lo_y, hi_y + 1) + 0.5)
            l1 = ((x2 - gx) * (y0 - gy) - (x0 - gx) * (y2 - gy)) / area
            l2 = ((x0 - gx) * (y1 - gy) - (x1 - gx) * (y0 - gy)) / area
            l0 = 1 - l1 - l2
            inside = (l0 >= -0.02) & (l1 >= -0.02) & (l2 >= -0.02)
            value = l0 * ws[a] + l1 * ws[b] + l2 * ws[c]
            block = image[lo_y:hi_y + 1, lo_x:hi_x + 1]
            block[inside] = np.maximum(block[inside], value[inside])
    evaluated.to_mesh_clear()
    # Hair grain: fine noise breaks the edge and the density like real short hair.
    rng = np.random.default_rng(7)
    grain = 0.75 + 0.25 * rng.random((size, size)).astype(np.float32)
    image = np.clip(image * grain, 0, 1)
    pixels = np.zeros((size, size, 4), dtype=np.float32)
    pixels[..., 0] = image
    pixels[..., 3] = 1
    img = bpy.data.images.new("Aubin_Beard", size, size, alpha=False)
    img.pixels = pixels.ravel()
    img.filepath_raw = os.path.join(OUT, "Aubin_Beard.png")
    img.file_format = "PNG"
    os.makedirs(OUT, exist_ok=True)
    img.save()
    print("AUBIN beard texels", int((image > 0.2).sum()))
    return img


def wrist_wraps():
    """Leather wraps on both forearms, just above the wrists; the hands stay bare for the interactions."""
    sweater, body = points(garment("sweater")), points(next(o for o in bpy.data.objects if o.name == "Human"))
    for side in ("l", "r"):
        elbow, wrist = bone("lowerarm_" + side)[0], bone("hand_" + side)[0]
        axis = (wrist - elbow).normalized()
        length = (wrist - elbow).length
        wrap = Piece("wrist_wrap_" + side)
        rings = []
        for k, at in enumerate((length - 0.10, length - 0.055, length - 0.015)):
            radii, u, v = profile(sweater + body, elbow, axis, at, 0.015, 0.035, reach=0.075)
            rings.append(wrap.ring(elbow, axis, u, v, radii, 0.009, at, sectors=SECTORS))
        for i in range(2):
            wrap.bridge(rings[i], rings[i + 1], i / 2, (i + 1) / 2)
        wrap.finish(borrow=[garment("sweater")])


def hide_covered_skin(human):
    """Skin under the knit, the trousers and the boots is removed (masked, then baked at export): moving shoulders
    and hips pushed it through the cloth (orange patches in the validation captures). Skin near a garment's opening
    (collar, cuffs, hems) stays, so no gap ever shows."""
    import bmesh as _bmesh
    from mathutils.kdtree import KDTree
    depsgraph = bpy.context.evaluated_depsgraph_get()
    coverings = []
    for g in (garment("sweater"), garment("pants"), garment("boot")):
        evaluated = g.evaluated_get(depsgraph)
        data = evaluated.to_mesh()
        bm = _bmesh.new()
        bm.from_mesh(data)
        every = [g.matrix_world @ v.co for v in bm.verts]
        edge = [g.matrix_world @ v.co for v in bm.verts if v.is_boundary]
        bm.free()
        evaluated.to_mesh_clear()
        trees = []
        for cloud in (every, edge):
            tree = KDTree(len(cloud))
            for i, p in enumerate(cloud):
                tree.insert(p, i)
            tree.balance()
            trees.append(tree)
        coverings.append(trees)
    masks = [m for m in human.modifiers if m.type == "MASK"]
    for m in masks:
        m.show_viewport = False                                     # evaluated indices then match the mesh's own
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = human.evaluated_get(depsgraph)
    data = evaluated.to_mesh()
    hidden = []
    for v in data.vertices:
        p = human.matrix_world @ v.co
        for every, edge in coverings:
            near, opening = every.find(p)[2], edge.find(p)[2]
            if near is not None and near < 0.03 and (opening is None or opening > 0.045):
                hidden.append(v.index)
                break
    evaluated.to_mesh_clear()
    for m in masks:
        m.show_viewport = True
    group = human.vertex_groups.new(name="covered_by_clothes")
    group.add(hidden, 1.0, "REPLACE")
    mask = human.modifiers.new("covered_by_clothes", "MASK")
    mask.vertex_group = group.name
    mask.invert_vertex_group = True
    print("AUBIN skin hidden under clothes:", len(hidden), "vertices")


# ------------------------------------------------------------ export and review

def export(human):
    root = ExportService.create_character_copy(human, name_suffix="_export")
    mesh = ObjectService.find_object_of_type_amongst_nearest_relatives(root, "Basemesh")
    ExportService.bake_modifiers_remove_helpers(mesh, bake_masks=True, bake_subdiv=False, remove_helpers=True, also_proxy=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in [root] + list(root.children_recursive):
        o.select_set(True)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Aubin.fbx"), use_selection=True, add_leaf_bones=False,
                             path_mode="COPY", embed_textures=False, mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_ALL")
    meshes = [o for o in root.children_recursive if o.type == "MESH"]
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
    print("AUBIN", len(root.data.bones), "bones", tris, "triangles", sorted(o.name for o in meshes))
    for o in [root] + list(root.children_recursive):
        o.hide_render = True


PALETTE = {"sweater": "#304C6B", "skirt": "#304C6B", "hood": "#192D46", "scarf_trim": "#B79A58", "scarf": "#DED4B9", "short02": "#1E1813", "belt": "#60412D", "pouch": "#60412D",
           "wrap": "#60412D", "pants": "#343D48", "boot": "#39291F"}


SKIN_TINT = (0.70, 0.58, 0.50)          # warm medium brown over the neutral skin scan; a player choice in Unity
BEARD = "#2A1E17"


def review(human, beard):
    skin = next(m for m in human.data.materials)
    nodes, links = skin.node_tree.nodes, skin.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    source = bsdf.inputs["Base Color"].links[0].from_socket
    tint = nodes.new("ShaderNodeMix"); tint.data_type = "RGBA"; tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1.0
    # ShaderNodeMix carries float, vector and colour sockets under the same names: the colour ones are 6, 7 and 2.
    links.new(source, tint.inputs[6]); tint.inputs[7].default_value = (*[c ** 2.2 for c in SKIN_TINT], 1)
    mask = nodes.new("ShaderNodeTexImage"); mask.image = beard; mask.image.colorspace_settings.name = "Non-Color"
    uvmap = nodes.new("ShaderNodeUVMap"); links.new(uvmap.outputs["UV"], mask.inputs["Vector"])
    hair = nodes.new("ShaderNodeMix"); hair.data_type = "RGBA"
    red = nodes.new("ShaderNodeSeparateColor")                   # the mask lives in R, like the game's _MarkMap
    links.new(mask.outputs["Color"], red.inputs[0])
    links.new(red.outputs[0], hair.inputs[0])
    links.new(tint.outputs[2], hair.inputs[6])
    hair.inputs[7].default_value = (*[(int(BEARD[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)], 1)
    links.new(hair.outputs[2], bsdf.inputs["Base Color"])
    for o in bpy.data.objects:
        if o.type != "MESH" or o.name.endswith("_export"):
            continue
        hexa = next((c for k, c in PALETTE.items() if k in o.name.lower()), None)
        if hexa is None:
            continue
        rgb = tuple(int(hexa[i:i + 2], 16) / 255 for i in (1, 3, 5))
        lin = tuple(c ** 2.2 for c in rgb)
        for m in o.data.materials:
            m.use_nodes = True
            bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            for link in list(bsdf.inputs["Base Color"].links):
                m.node_tree.links.remove(link)
            bsdf.inputs["Base Color"].default_value = (*lin, 1)
            bsdf.inputs["Roughness"].default_value = 0.85
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in {e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items} else "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = 900, 1400
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    scene.camera = cam
    for name, energy, rot in (("key", 3.5, (math.radians(50), 0, math.radians(30))), ("fill", 1.3, (math.radians(65), 0, math.radians(-140))), ("rim", 1.5, (math.radians(60), 0, math.radians(170)))):
        light = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN"))
        light.data.energy = energy
        light.rotation_euler = rot
        scene.collection.objects.link(light)
    world = bpy.data.worlds.new("w")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.45, 0.47, 0.5, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    scene.world = world
    for name, location, target, lens in (("aubin_face", (0, -4.3, 1.0), (0, 0, 0.93), 50), ("aubin_dos", (0, 4.3, 1.0), (0, 0, 0.93), 50),
                                         ("aubin_profil", (4.3, 0, 1.0), (0, 0, 0.93), 50), ("aubin_portrait", (0.35, -1.25, 1.72), (0, 0, 1.66), 85)):
        cam.location = Vector(location)
        cam.data.lens = lens
        cam.rotation_euler = (Vector(target) - cam.location).to_track_quat("-Z", "Y").to_euler()
        if name == "aubin_portrait":
            scene.render.resolution_x, scene.render.resolution_y = 1100, 1100
        scene.render.filepath = os.path.join(OUT, name + ".png")
        bpy.ops.render.render(write_still=True)


human = make_human()
dress(human)
beard = beard_mask(human)
tunic_skirt_and_belt()
tuck_trousers()
scarf_and_hood()
wrist_wraps()
hide_covered_skin(human)
export(human)
review(human, beard)
