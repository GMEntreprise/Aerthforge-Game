"""Original Lumelin: a small, long-eared forest animal with a glowing tail tip. Mesh, rig, colours and animations.
Usage: blender -b -P build_lumelin.py -- <output fbx> <preview dir>"""
import bpy, math, os, sys
import numpy as np
from mathutils import Vector, Matrix

OUT, PREVIEW = sys.argv[-2:]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
FPS = 30
scene.render.fps = FPS


def ellipsoid(c, r, rot=(0, 0, 0), seg=28):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, location=c, rotation=rot)
    o = bpy.context.object
    o.scale = r
    return o


def limb(points, radii):
    """Chain of overlapping spheres along a polyline: the remesher turns it into one smooth limb."""
    made = []
    for (a, b), (ra, rb) in zip(zip(points, points[1:]), zip(radii, radii[1:])):
        a, b = Vector(a), Vector(b)
        n = max(2, int((b - a).length / (min(ra, rb) * 0.35)))
        for i in range(n + 1):
            t = i / n
            r = ra + (rb - ra) * t
            made.append(ellipsoid(a.lerp(b, t), (r, r, r), seg=16))
    return made


def merge(objects, name, voxel, smooth, factor=0.6):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    o = bpy.context.object
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    o.name = name
    m = o.modifiers.new("r", "REMESH")
    m.mode, m.voxel_size = "VOXEL", voxel
    bpy.ops.object.modifier_apply(modifier="r")
    m = o.modifiers.new("s", "SMOOTH")
    m.iterations, m.factor = smooth, factor
    bpy.ops.object.modifier_apply(modifier="s")
    bpy.ops.object.shade_smooth()
    return o


# Faces -Y. Shoulder height about 0.30 m, nose to rump 0.55 m.
LEGS = {  # hip, knee, ankle, toe
    "fl": [(0.062, -0.135, 0.235), (0.066, -0.118, 0.135), (0.066, -0.142, 0.045), (0.066, -0.172, 0.018)],
    "hl": [(0.066, 0.150, 0.235), (0.078, 0.118, 0.145), (0.076, 0.185, 0.068), (0.074, 0.150, 0.018)],
}
TAIL = [(0, 0.205, 0.285), (0, 0.285, 0.315), (0, 0.365, 0.375), (0, 0.415, 0.465), (0, 0.415, 0.555)]
NECK, HEAD = (0, -0.185, 0.335), (0, -0.235, 0.425)
EAR = [(0.050, -0.215, 0.475), (0.098, -0.185, 0.590), (0.135, -0.140, 0.690)]
flip = lambda p: (-p[0], p[1], p[2])

parts = [ellipsoid((0, 0.02, 0.275), (0.092, 0.185, 0.098)), ellipsoid((0, -0.115, 0.275), (0.088, 0.105, 0.105)), ellipsoid((0, 0.140, 0.268), (0.094, 0.095, 0.098))]
parts += [ellipsoid((0, -0.165, 0.265), (0.070, 0.060, 0.082))]  # Chest ruff.
parts += limb([(0, -0.15, 0.30), NECK, (0, -0.215, 0.39)], [0.074, 0.062, 0.062])
parts += [ellipsoid(HEAD, (0.088, 0.086, 0.078)), ellipsoid((0, -0.300, 0.402), (0.046, 0.055, 0.036)), ellipsoid((0, -0.345, 0.400), (0.026, 0.022, 0.021))]
for s in (1, -1):
    parts += [ellipsoid((0.050 * s, -0.262, 0.398), (0.042, 0.046, 0.036))]  # Cheeks.
    for name, leg in LEGS.items():
        pts = [(p[0] * s, p[1], p[2]) for p in leg]
        parts += limb(pts, [0.050, 0.030, 0.020, 0.022] if name == "fl" else [0.068, 0.038, 0.021, 0.022])
        parts += [ellipsoid((pts[3][0], pts[3][1] - 0.010, 0.018), (0.026, 0.036, 0.018))]
    # Tufts of fur: cheeks and shoulders.
    for (c, size, tilt) in (((0.074, -0.232, 0.392), (0.016, 0.038, 0.022), (0.5, 0, -0.5)), ((0.068, -0.222, 0.370), (0.015, 0.034, 0.018), (0.8, 0, -0.4)), ((0.070, -0.150, 0.262), (0.020, 0.026, 0.050), (0.3, 0, 0))):
        parts += [ellipsoid((c[0] * s, c[1], c[2]), size, (tilt[0], 0, tilt[2] * -s), 14)]
for i, (y, z, w) in enumerate(((-0.212, 0.318, 0.036), (-0.216, 0.285, 0.042), (-0.205, 0.250, 0.036), (-0.185, 0.222, 0.028))):
    parts += [ellipsoid((0, y, z), (w, 0.024, 0.032), (0.5, 0, 0), 16)]
parts += limb(TAIL, [0.030, 0.056, 0.076, 0.064, 0.010])
body = merge(parts, "Lumelin_Body", 0.0085, 7)

ears = []
for s in (1, -1):
    pts = [(p[0] * s, p[1], p[2]) for p in EAR]
    for i in range(22):
        t = i / 21
        p = Vector(pts[0]).lerp(pts[1], t * 2) if t < 0.5 else Vector(pts[1]).lerp(pts[2], t * 2 - 1)
        w = 0.040 * math.sin(math.pi * min(1, 0.16 + t * 0.84)) ** 0.75 + 0.003
        ears.append(ellipsoid(p, (w, 0.013, 0.016), (0, 0.42 * s, 0.35 * s), 12))
ears = merge(ears, "Lumelin_Ears", 0.0055, 6, 0.5)

eyes = []
for s in (1, -1):
    eyes.append(ellipsoid((0.0525 * s, -0.287, 0.440), (0.0215, 0.0165, 0.0245), (0, 0, 0.62 * s), 24))
bpy.ops.object.select_all(action="DESELECT")
for e in eyes:
    e.select_set(True)
bpy.context.view_layer.objects.active = eyes[0]
bpy.ops.object.join()
eyes = bpy.context.object
eyes.name = "Lumelin_Eyes"
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.shade_smooth()
nose = ellipsoid((0, -0.364, 0.410), (0.0125, 0.009, 0.0095), seg=16)
nose.name = "Lumelin_Nose"
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bpy.ops.object.shade_smooth()

# ---------------------------------------------------------------- colours (linear)
lin = lambda h: np.array([((int(h[i:i + 2], 16) / 255 + 0.055) / 1.055) ** 2.4 for i in (1, 3, 5)])
CREAM, WARM, DARK, GLOW, ROSE = lin("#F3E3C3"), lin("#B07A48"), lin("#5F3C26"), lin("#BFEFFF"), lin("#D9A088")
ramp = lambda x, a, b: np.clip((x - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((x - a) / (b - a), 0, 1))
seg_dist = lambda p, a, b: np.linalg.norm(p - (a + np.clip(((p - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)[:, None] * (b - a)), axis=1)


def paint(o, colour):
    me = o.data
    co = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", co)
    no = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("normal", no)
    c = colour(co.reshape(-1, 3), no.reshape(-1, 3))
    a = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    a.data.foreach_set("color", np.concatenate([c, np.ones((len(c), 1))], 1).astype(np.float32).ravel())


def fur(p, n):
    noise = np.sin(p[:, 0] * 71 + p[:, 1] * 53) * np.sin(p[:, 1] * 89 + p[:, 2] * 61) * 0.5 + 0.5
    back = ramp(n[:, 2] + (noise - 0.5) * 0.35 + (p[:, 2] - 0.27) * 2.0, -0.35, 0.55)
    c = CREAM + (WARM - CREAM) * back[:, None]
    stripe = np.exp(-(p[:, 0] / 0.020) ** 2) * ramp(n[:, 2], 0.3, 0.9) * (p[:, 1] < 0.2)
    c = c + (DARK - c) * (stripe * 0.55)[:, None]
    face = ramp(-p[:, 1], 0.235, 0.300) * (p[:, 2] < 0.452) * (p[:, 2] > 0.34)
    c = c + (CREAM - c) * face[:, None]
    patch = np.exp(-(((np.abs(p[:, 0]) - 0.052) / 0.026) ** 2 + ((p[:, 2] - 0.447) / 0.036) ** 2)) * (p[:, 1] < -0.22)
    c = c + (DARK - c) * (patch * 0.55)[:, None]
    sock = ramp(-p[:, 2], -0.105, -0.045) * (np.abs(p[:, 0]) > 0.03)
    c = c + (DARK - c) * (sock * 0.85)[:, None]
    tail = p[:, 1] > 0.27
    c = np.where(tail[:, None], CREAM + (WARM - CREAM) * ramp(-p[:, 2], -0.50, -0.36)[:, None], c)
    return c * (0.92 + 0.12 * noise)[:, None]


def ear_colour(p, n):
    inner = ramp(-n[:, 1], 0.15, 0.6)
    tip = ramp(p[:, 2], 0.60, 0.68)
    c = WARM + (ROSE - WARM) * inner[:, None]
    return c + (DARK - c) * (tip * 0.9)[:, None]


# The glowing tip is its own part, so that it can have its own light.
bpy.context.view_layer.objects.active = body
tip_faces = [f.index for f in body.data.polygons if f.center.z > 0.482 and f.center.y > 0.33]
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
for f in body.data.polygons:
    f.select = f.index in set(tip_faces) if len(tip_faces) < 64 else False
chosen = np.zeros(len(body.data.polygons), dtype=bool)
chosen[tip_faces] = True
body.data.polygons.foreach_set("select", chosen)
body.data.edges.foreach_set("select", np.zeros(len(body.data.edges), dtype=bool))
body.data.vertices.foreach_set("select", np.zeros(len(body.data.vertices), dtype=bool))
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_mode(type="FACE")
bpy.ops.object.mode_set(mode="OBJECT")
body.data.polygons.foreach_set("select", chosen)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.separate(type="SELECTED")
bpy.ops.object.mode_set(mode="OBJECT")
tip = next(o for o in bpy.context.selected_objects if o is not body)
tip.name = "Lumelin_TailTip"
for o in (body, tip):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    d = o.modifiers.new("d", "DECIMATE")
    d.ratio = 0.34
    bpy.ops.object.modifier_apply(modifier="d")
bpy.ops.object.select_all(action="DESELECT")
ears.select_set(True)
bpy.context.view_layer.objects.active = ears
d = ears.modifiers.new("d", "DECIMATE")
d.ratio = 0.4
bpy.ops.object.modifier_apply(modifier="d")

paint(body, fur)
paint(tip, lambda p, n: CREAM + (GLOW - CREAM) * ramp(p[:, 2], 0.48, 0.53)[:, None])
paint(ears, ear_colour)
paint(eyes, lambda p, n: np.tile(np.array([1.0, 1.0, 1.0]), (len(p), 1)))
paint(nose, lambda p, n: np.tile(lin("#2B1C18"), (len(p), 1)))


def uv_planar(o, about=None):
    me = o.data
    uv = me.uv_layers.new(name="UVMap")
    for loop in me.loops:
        p = me.vertices[loop.vertex_index].co
        uv.data[loop.index].uv = (p.y * 3 + p.x, p.z * 3) if about is None else about(p)


for o in (body, tip, ears, nose):
    uv_planar(o)


def eye_uv(p):
    s = 1 if p.x > 0 else -1
    c = Vector((0.0525 * s, -0.287, 0.440))
    look = Vector((math.sin(0.30) * s, -math.cos(0.30), 0.05)).normalized()
    side = look.cross(Vector((0, 0, 1))).normalized()
    d = p - c
    return (0.5 + d.dot(side) / 0.050, 0.5 + d.z / 0.054)


uv_planar(eyes, eye_uv)

# Eye texture: amber iris, tall pupil, two highlights.
S = 128
v, u = np.mgrid[0:S, 0:S] / (S - 1) * 2 - 1
r = np.sqrt(u ** 2 + v ** 2)
iris = np.stack([0.95 - 0.35 * r, 0.60 - 0.36 * r, 0.14 - 0.08 * r], -1) * (0.9 + 0.1 * np.sin(np.arctan2(v, u) * 18))[..., None]
pupil = np.clip(((u / 0.34) ** 2 + (v / 0.52) ** 2 - 1) * 5 + 0.5, 0, 1)[..., None]
img = iris * pupil + 0.02 * (1 - pupil)
img = img * np.clip((0.96 - r) * 9, 0.08, 1)[..., None]
for cx, cy, w in ((-0.28, 0.36, 0.19), (0.26, -0.30, 0.09)):
    img = np.maximum(img, np.clip((w - np.sqrt((u - cx) ** 2 + (v - cy) ** 2)) * 18, 0, 1)[..., None])
folder = os.path.dirname(OUT)
os.makedirs(folder + "/Textures", exist_ok=True)
eye_img = bpy.data.images.new("T_Lumelin_Eye", S, S)
eye_img.pixels.foreach_set(np.concatenate([np.clip(img, 0, 1), np.ones((S, S, 1))], -1).astype(np.float32).ravel())
eye_img.file_format = "PNG"
eye_img.save(filepath=folder + "/Textures/T_Lumelin_Eye.png")


def material(name, emission=None, texture=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes, links = m.node_tree.nodes, m.node_tree.links
    shade = nodes["Principled BSDF"]
    shade.inputs["Roughness"].default_value = 0.25 if texture else 0.9
    if texture:
        t = nodes.new("ShaderNodeTexImage")
        t.image = texture
    else:
        t = nodes.new("ShaderNodeVertexColor")
        t.layer_name = "Col"
    links.new(t.outputs["Color"], shade.inputs["Base Color"])
    if emission:
        shade.inputs["Emission Color"].default_value = (*emission, 1)
        shade.inputs["Emission Strength"].default_value = 1.6
    return m


fur_m = material("MI_LumelinFur")
for o, m in ((body, fur_m), (ears, fur_m), (nose, fur_m), (tip, material("MI_LumelinGlow", (0.35, 0.8, 1.0))), (eyes, material("MI_LumelinEye", None, eye_img))):
    o.data.materials.clear()
    o.data.materials.append(m)

# ---------------------------------------------------------------- rig
bpy.ops.object.armature_add(location=(0, 0, 0))
rig = bpy.context.object
rig.name = "LumelinRig"
bpy.ops.object.mode_set(mode="EDIT")
eb = rig.data.edit_bones
eb.remove(eb[0])


def bone(name, a, b, parent=None, connected=False):
    e = eb.new(name)
    e.head, e.tail = a, b
    e.roll = 0
    if parent:
        e.parent = eb[parent]
        e.use_connect = connected
    return e


bone("root", (0, 0, 0), (0, 0, 0.08)).use_deform = False
bone("hips", (0, 0.17, 0.28), (0, 0.04, 0.285), "root")
bone("spine", (0, 0.04, 0.285), (0, -0.08, 0.285), "hips", True)
bone("chest", (0, -0.08, 0.285), (0, -0.15, 0.30), "spine", True)
bone("neck", (0, -0.15, 0.30), (0, -0.205, 0.385), "chest", True)
bone("head", (0, -0.205, 0.385), (0, -0.33, 0.420), "neck", True)
for side, s in (("l", 1), ("r", -1)):
    e = [(p[0] * s, p[1], p[2]) for p in EAR]
    bone("ear_01_" + side, e[0], e[1], "head")
    bone("ear_02_" + side, e[1], e[2], "ear_01_" + side, True)
    for kind, parent in (("fl", "chest"), ("hl", "hips")):
        q = [(p[0] * s, p[1], p[2]) for p in LEGS[kind]]
        base = "front" if kind == "fl" else "hind"
        bone(f"{base}_upper_{side}", q[0], q[1], parent)
        bone(f"{base}_lower_{side}", q[1], q[2], f"{base}_upper_{side}", True)
        bone(f"{base}_foot_{side}", q[2], q[3], f"{base}_lower_{side}", True)
for i in range(4):
    bone(f"tail_0{i + 1}", TAIL[i], TAIL[i + 1], "hips" if i == 0 else f"tail_0{i}", i > 0)
bpy.ops.object.mode_set(mode="OBJECT")

names = [b.name for b in rig.data.bones if b.use_deform]
heads = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in rig.data.bones}


def allowed(name, p):
    """Keeps a bone's influence on its own side and region."""
    ok = np.ones(len(p), dtype=bool)
    if name.endswith("_l"):
        ok &= p[:, 0] > -0.004
    if name.endswith("_r"):
        ok &= p[:, 0] < 0.004
    if name.startswith(("front", "hind")):
        ok &= p[:, 2] < 0.275
    if "lower" in name or "foot" in name:
        ok &= p[:, 2] < 0.175
    if name.startswith("tail"):
        ok &= p[:, 1] > 0.17
    if name.startswith("ear"):
        ok &= False
    return ok


def skin(o, weight, smooth=0):
    p = np.empty(len(o.data.vertices) * 3)
    o.data.vertices.foreach_get("co", p)
    w = weight(p.reshape(-1, 3))
    if smooth:
        edges = np.empty(len(o.data.edges) * 2, dtype=np.int64)
        o.data.edges.foreach_get("vertices", edges)
        a, b = edges.reshape(-1, 2).T
        m = np.stack(list(w.values()), 1)
        for _ in range(smooth):
            total, count = m.copy(), np.ones(len(m))
            np.add.at(total, a, m[b]); np.add.at(total, b, m[a])
            np.add.at(count, a, 1); np.add.at(count, b, 1)
            m = total / count[:, None]
        top = np.sort(m, axis=1)[:, -4][:, None]
        m = np.where(m >= top, m, 0)
        m /= m.sum(1, keepdims=True)
        w = {n: m[:, i] for i, n in enumerate(w)}
    groups = {n: o.vertex_groups.new(name=n) for n in w}
    for n, values in w.items():
        for i in np.nonzero(values > 0.01)[0]:
            groups[n].add([int(i)], float(values[i]), "REPLACE")
    o.parent = rig
    o.modifiers.new("Armature", "ARMATURE").object = rig


def by_distance(p):
    d = np.stack([np.where(allowed(n, p), seg_dist(p, *heads[n]), 9.0) for n in names], 1)
    reach = np.array([0.7 if n.startswith(("front", "hind")) else 1.0 for n in names])
    w = 1 / (np.maximum(d * reach, 0.004)) ** 5
    for _ in range(1):
        order = np.sort(w, axis=1)[:, -4][:, None]
        w = np.where(w >= order, w, 0)
    w /= w.sum(1, keepdims=True)
    # The whole skull follows the head.
    skull = (p[:, 1] < -0.215) & (p[:, 2] > 0.372) | (p[:, 2] > 0.41) & (p[:, 1] < -0.1)
    w[skull] = 0
    w[skull, names.index("head")] = 1
    return {n: w[:, i] for i, n in enumerate(names)}


def ear_weights(p):
    out = {}
    for side, s in (("l", 1), ("r", -1)):
        mine = p[:, 0] * s > 0
        t = ramp(p[:, 2], 0.555, 0.625)
        base = ramp(-p[:, 2], -0.500, -0.470)
        out["ear_02_" + side] = mine * t
        out["ear_01_" + side] = mine * (1 - t) * (1 - base)
        out["head"] = out.get("head", 0) + mine * (1 - t) * base
    return out


skin(body, by_distance, 12)
skin(tip, lambda p: {"tail_04": np.ones(len(p)) * ramp(p[:, 2], 0.46, 0.50), "tail_03": 1 - ramp(p[:, 2], 0.46, 0.50)})
skin(ears, ear_weights)
for o in (eyes, nose):
    skin(o, lambda p: {"head": np.ones(len(p))})

# ---------------------------------------------------------------- animation
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="POSE")
pose = rig.pose.bones
REST = {b.name: b.bone.matrix_local.to_3x3() for b in pose}


def turn(name, x=0, y=0, z=0):
    """Rotation around world axes at rest: x pitches forward and back, z yaws, y rolls."""
    m = REST[name]
    r = Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y") @ Matrix.Rotation(math.radians(x), 3, "X")
    pose[name].rotation_mode = "QUATERNION"
    pose[name].rotation_quaternion = (m.inverted() @ r @ m).to_quaternion()


def shift(name, x=0, y=0, z=0):
    pose[name].location = REST[name].inverted() @ Vector((x, y, z))


def clear():
    for b in pose:
        b.rotation_mode = "QUATERNION"
        b.rotation_quaternion = (1, 0, 0, 0)
        b.location = (0, 0, 0)


def clip(name, seconds, frame, step=1):
    action = bpy.data.actions.new(name)
    rig.animation_data_create()
    rig.animation_data.action = action
    last = int(round(seconds * FPS))
    for f in range(0, last + 1, step):
        clear()
        frame(f / last)
        for b in pose:
            b.keyframe_insert("rotation_quaternion", frame=f)
            b.keyframe_insert("location", frame=f)
    action.use_fake_user = True
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, 0, action).name = name
    track.mute = True
    rig.animation_data.action = None
    return action


TAU = math.tau
sin = lambda x: math.sin(TAU * x)


def soft_tail(t, sway, lift, cycles=1):
    for i in range(4):
        turn(f"tail_0{i + 1}", x=lift * (0.6 + 0.2 * i) + 2 * sin(t * cycles - 0.12 * i), z=sway * sin(t * cycles - 0.13 * i) * (0.5 + 0.35 * i))


def ears_pose(back=0, spread=0, flick=0.0, t=0):
    for side, s in (("l", 1), ("r", -1)):
        f = flick * max(0, math.sin(TAU * t * 1 + (0.4 if s > 0 else 2.3))) ** 24
        turn("ear_01_" + side, x=back + f, y=-spread * s)
        turn("ear_02_" + side, x=back * 0.7 + f * 0.6)


def idle(t):
    breath = sin(t * 2)
    shift("hips", z=0.0012 * breath)
    turn("chest", x=0.9 * breath)
    turn("neck", x=-1.5 * breath, z=7 * sin(t))
    turn("head", z=9 * sin(t - 0.05), y=3 * sin(t + 0.2))
    soft_tail(t, 9, 0)
    ears_pose(flick=22, t=t)


def alert(t):
    breath = sin(t * 2)
    turn("chest", x=-4 + 0.8 * breath)
    turn("neck", x=-13 - breath)
    turn("head", x=8, y=5 * sin(t))
    soft_tail(t, 13, -10, 2)
    ears_pose(back=-9, spread=-5, flick=10, t=t)


def leg(name, side, upper, lower, foot):
    turn(f"{name}_upper_{side}", x=upper)
    turn(f"{name}_lower_{side}", x=lower)
    turn(f"{name}_foot_{side}", x=foot)


def gait(t, swing, lift, phases, bounce, spine):
    for (name, side), phase in phases.items():
        p = (t + phase) % 1
        stance = 0.58
        if p < stance:  # Foot travels back at constant speed while it carries weight.
            u = 1 - 2 * p / stance
            raise_ = 0.0
        else:
            q = (p - stance) / (1 - stance)
            u = -math.cos(math.pi * q)
            raise_ = math.sin(math.pi * q)
        # Positive pitch around X swings a downward bone backwards (+Y), so forward is negative.
        if name == "front":
            leg(name, side, -swing * u * 0.95 - lift * 0.35 * raise_, lift * raise_, -lift * 0.35 * raise_ + swing * u * 0.25)
        else:
            leg(name, side, -swing * u * 0.9 - lift * 0.45 * raise_, lift * 0.75 * raise_, -lift * 0.2 * raise_ + swing * u * 0.25)
    shift("hips", z=bounce * math.cos(TAU * 2 * t))
    turn("hips", z=spine * sin(t))
    turn("spine", z=-spine * sin(t))
    turn("neck", x=2 * math.cos(TAU * 2 * t + 0.6))
    turn("head", x=-2 * math.cos(TAU * 2 * t + 0.6))


def walk(t):
    gait(t, 25, 42, {("hind", "l"): 0, ("front", "l"): 0.25, ("hind", "r"): 0.5, ("front", "r"): 0.75}, 0.004, 4)
    soft_tail(t, 8, 4)
    ears_pose(back=5 + 3 * math.cos(TAU * 2 * t))


def run(t):
    arch = sin(t)
    gait(t, 40, 62, {("hind", "l"): 0.0, ("hind", "r"): 0.10, ("front", "l"): 0.52, ("front", "r"): 0.62}, 0.0, 0)
    shift("hips", z=0.020 * math.cos(TAU * (t - 0.1)))
    turn("hips", x=9 * arch)
    turn("spine", x=-11 * arch)
    turn("chest", x=-5 * arch)
    turn("neck", x=12 + 5 * arch)
    turn("head", x=-8)
    soft_tail(t, 2, 24)
    ears_pose(back=34 + 6 * arch)


def rest(t):
    breath = sin(t)
    shift("hips", z=-0.158 + 0.002 * breath)
    turn("chest", x=1.3 * breath)
    for side, s in (("l", 1), ("r", -1)):
        leg("front", side, 48, -128, 6)
        leg("hind", side, -62, 78, -62)
    turn("neck", x=20, z=14)
    turn("head", x=4, z=14, y=-9)
    for i, (x, z) in enumerate(((-38, 24), (-26, 44), (-30, 46), (-38, 40))):
        turn(f"tail_0{i + 1}", x=x, z=z)
    ears_pose(back=24, spread=-4)


for name, seconds, f in (("Lumelin_Idle", 4, idle), ("Lumelin_Alert", 3, alert), ("Lumelin_Walk", 0.8, walk), ("Lumelin_Run", 0.46, run), ("Lumelin_Rest", 4, rest)):
    clip(name, seconds, f)

# ---------------------------------------------------------------- preview
bpy.ops.object.mode_set(mode="OBJECT")
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = scene.render.resolution_y = 480
world = bpy.data.worlds.new("w")
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.45, 0.55, 0.65, 1)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
sun.data.energy = 3
sun.rotation_euler = (0.8, 0.2, 0.6)
scene.collection.objects.link(sun)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
scene.collection.objects.link(cam)
scene.camera = cam
cam.data.lens = 60
os.makedirs(PREVIEW, exist_ok=True)


def shoot(name, action, frame, yaw, pitch=12, reach=1.9, centre=(0, 0.0, 0.30)):
    rig.animation_data.action = bpy.data.actions[action]
    if hasattr(rig.animation_data, "action_slot") and rig.animation_data.action_slot is None:
        rig.animation_data.action_slot = bpy.data.actions[action].slots[0]
    scene.frame_set(frame)
    a, b = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b)))
    cam.location = Vector(centre) + d * reach
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = f"{PREVIEW}/{name}.png"
    bpy.ops.render.render(write_still=True)


shoot("lum_1", "Lumelin_Idle", 0, 40)
shoot("lum_2", "Lumelin_Alert", 10, 15, 6, 1.1, (0, -0.2, 0.45))
shoot("lum_3", "Lumelin_Walk", 0, 90)
shoot("lum_4", "Lumelin_Walk", 12, 90)
shoot("lum_5", "Lumelin_Run", 4, 90)
shoot("lum_6", "Lumelin_Rest", 10, 60, 25)
rig.animation_data.action = None
scene.frame_set(0)
for t in rig.animation_data.nla_tracks:
    t.mute = False
bpy.ops.object.select_all(action="DESELECT")
for o in (rig, body, tip, ears, eyes, nose):
    o.select_set(True)
bpy.context.view_layer.objects.active = rig
os.makedirs(folder, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=True, bake_anim_use_nla_strips=True,
                         bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0, colors_type="LINEAR", mesh_smooth_type="FACE", apply_scale_options="FBX_SCALE_ALL")
print("LUMELIN", {o.name: len(o.data.polygons) for o in (body, tip, ears, eyes, nose)})
