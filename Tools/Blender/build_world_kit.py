"""Original Aetherforge world kit: meshes and painterly tileable textures.
Usage: blender -b -P build_world_kit.py -- <content dir> <preview png>"""
import bpy, bmesh, math, os, random, sys
import numpy as np
from mathutils import Matrix, Vector

OUT, PREVIEW = sys.argv[-2:]
MODELS, TEX = OUT + "/Environments/Models", OUT + "/Environments/Textures"
os.makedirs(MODELS, exist_ok=True)
os.makedirs(TEX, exist_ok=True)
random.seed(7)
rng = np.random.default_rng(7)
N = 1024

# ---------------------------------------------------------------- textures


def noise(period, octaves=4, gain=0.5, seed=0):
    """Tileable gradient noise in [0, 1]."""
    r = np.random.default_rng(seed)
    out, amp, total = np.zeros((N, N)), 1.0, 0.0
    for o in range(octaves):
        p = period * 2 ** o
        ang = r.random((p, p)) * math.tau
        gx, gy = np.cos(ang), np.sin(ang)
        c = np.arange(N) * p / N
        i, f = c.astype(int), c % 1
        y0, x0 = np.meshgrid(i, i, indexing="ij")
        fy, fx = np.meshgrid(f, f, indexing="ij")
        y1, x1 = (y0 + 1) % p, (x0 + 1) % p
        u, v = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        d = lambda yy, xx, dy, dx: gx[yy, xx] * dx + gy[yy, xx] * dy
        a = d(y0, x0, fy, fx) * (1 - u) + d(y0, x1, fy, fx - 1) * u
        b = d(y1, x0, fy - 1, fx) * (1 - u) + d(y1, x1, fy - 1, fx - 1) * u
        out += (a * (1 - v) + b * v) * amp
        total += amp
        amp *= gain
    return np.clip(out / total * 0.9 + 0.5, 0, 1)


def cells(count, seed, jitter=0.8):
    """Tileable Voronoi: (distance to border, cell id random value)."""
    r = np.random.default_rng(seed)
    g = np.arange(count)
    py, px = np.meshgrid(g, g, indexing="ij")
    pts = np.stack([px + 0.5 + (r.random((count, count)) - 0.5) * jitter, py + 0.5 + (r.random((count, count)) - 0.5) * jitter], -1)
    val = r.random((count, count))
    c = (np.arange(N) + 0.5) * count / N
    Y, X = np.meshgrid(c, c, indexing="ij")
    d1, d2, ident = np.full((N, N), 9.0), np.full((N, N), 9.0), np.zeros((N, N))
    for oy in (-1, 0, 1):
        for ox in (-1, 0, 1):
            iy, ix = Y.astype(int) + oy, X.astype(int) + ox
            p = pts[iy % count, ix % count]
            dx, dy = p[..., 0] + (ix - ix % count) - X, p[..., 1] + (iy - iy % count) - Y
            d = np.sqrt(dx * dx + dy * dy)
            near = d < d1
            d2 = np.where(near, d1, np.minimum(d2, d))
            ident = np.where(near, val[iy % count, ix % count], ident)
            d1 = np.where(near, d, d1)
    return d2 - d1, ident


def ramp(t, colours):
    t = np.clip(t, 0, 1) * (len(colours) - 1)
    i = np.minimum(t.astype(int), len(colours) - 2)
    c = np.array([[int(h[k:k + 2], 16) / 255 for k in (1, 3, 5)] for h in colours])
    return c[i] + (c[i + 1] - c[i]) * (t - i)[..., None]


def save(name, rgb, data=False):
    img = bpy.data.images.new(name, N, N, alpha=False, is_data=data)
    px = np.ones((N, N, 4), dtype=np.float32)
    px[..., :3] = np.clip(rgb, 0, 1)
    img.pixels.foreach_set(px.ravel())
    img.file_format = "PNG"
    img.save(filepath=f"{TEX}/{name}.png")


def save_normal(name, height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.stack([-dx, -dy, np.ones_like(dx)], -1)
    save(name, n / np.linalg.norm(n, axis=-1, keepdims=True) * 0.5 + 0.5, True)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def textures():
    big, mid, fine = noise(3, 3, seed=1), noise(10, 4, seed=2), noise(48, 3, seed=3)
    # Brush strokes: noise stretched along one axis reads as painted blades.
    strokes = noise(16, 3, seed=4)
    strokes = np.roll(strokes, 0)[:, (np.arange(N) * 5) % N]
    save("T_Ground_Grass", ramp(big * 0.45 + mid * 0.3 + strokes * 0.35 - 0.05, ["#3c5a24", "#557a2c", "#6d9235", "#8aa844"]))
    save_normal("T_Ground_Grass_Normal", strokes * 0.6 + fine * 0.4, 5)

    d, ident = cells(22, 5)
    pebble = smooth(0.05, 0.22, d) * (ident > 0.80)
    dirt = ramp(mid * 0.6 + fine * 0.25 + big * 0.25 - 0.05, ["#6b4b31", "#86623f", "#a17c53", "#b8976c"])
    save("T_Ground_Dirt", dirt * (1 - pebble[..., None]) + ramp(0.3 + 0.5 * fine, ["#7f7668", "#aaa08e", "#c4baa6"]) * pebble[..., None])
    save_normal("T_Ground_Dirt_Normal", pebble * 0.5 + mid * 0.5 + fine * 0.2, 9)

    leaves, leaf_id = cells(40, 6, 1.0)
    litter = smooth(0.08, 0.2, leaves) * (leaf_id > 0.72)
    floor = ramp(big * 0.5 + mid * 0.55 - 0.03, ["#33401f", "#465629", "#5b6a31", "#6f7a3d"])
    save("T_Ground_Forest", floor * (1 - 0.8 * litter[..., None]) + ramp(leaf_id * 3.5 - 2.5, ["#7a5427", "#a06a2c", "#8d7a36"]) * 0.8 * litter[..., None])
    save_normal("T_Ground_Forest_Normal", litter * 0.4 + mid * 0.6 + fine * 0.3, 7)

    for name, count, seed, pal, joint in (("T_Ground_Cobble", 9, 8, ["#6d6a68", "#8a8680", "#a39c90", "#b7ad9b"], "#57503f"),
                                          ("T_AncientStone", 5, 9, ["#6c7378", "#858a8b", "#9c9f99", "#b3b2a6"], "#4b5049")):
        d, ident = cells(count, seed, 0.75)
        edge = d + (mid - 0.5) * 0.10
        stone = smooth(0.03, 0.14, edge)
        col = ramp(ident * 0.55 + mid * 0.35 + fine * 0.2 - 0.05, pal) * (0.82 + 0.25 * smooth(0.05, 0.45, edge))[..., None]
        moss = smooth(0.56, 0.72, big) * (1 - 0.55 * stone)
        col = col * stone[..., None] + ramp(fine, [joint, joint]) * (1 - stone[..., None])
        col = col * (1 - 0.6 * moss[..., None]) + ramp(mid, ["#4d6230", "#6c8040"]) * 0.6 * moss[..., None]
        save(name, col)
        save_normal(name + "_Normal", smooth(0.0, 0.25, edge) * 0.9 + fine * 0.12 + mid * 0.15, 7)

    ridges = np.abs(noise(6, 5, seed=11) - 0.5) * 2
    save("T_Ground_Rock", ramp(mid * 0.6 + (1 - ridges) * 0.35, ["#5f6267", "#7c7d7e", "#96948f", "#aeaaa0"]))
    save_normal("T_Ground_Rock_Normal", 1 - ridges + mid * 0.4, 9)
    save_normal("T_Water_Normal", noise(8, 4, seed=12), 10)
    save("T_Noise", np.stack([noise(4, 5, seed=13), noise(8, 4, seed=14), noise(16, 3, seed=15)], -1), True)

# ---------------------------------------------------------------- meshes


def mat(name, colour=(0.6, 0.6, 0.6)):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*colour, 1)
    return m


def finish(name, bm, materials, angle=35, uv_scale=0.5):
    """Box-projected UVs at constant texel density, hard edges above the angle."""
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        axis = max(range(3), key=lambda k: abs(n[k]))
        a, b = [(1, 2), (0, 2), (0, 1)][axis]
        for l in f.loops:
            l[uv].uv = (l.vert.co[a] * uv_scale, l.vert.co[b] * uv_scale)
        f.smooth = True
    for e in bm.edges:
        e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(0) < math.radians(angle)
    data = bpy.data.meshes.new(name)
    bm.to_mesh(data)
    bm.free()
    for m in materials:
        data.materials.append(m)
    o = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(o)
    return o


def block(bm, size, matrix, bevel=0.03, wobble=0.0, index=0, segments=1):
    part = bmesh.new()
    bmesh.ops.create_cube(part, size=1)
    for v in part.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    if bevel:
        bmesh.ops.bevel(part, geom=list(part.edges), offset=bevel, segments=segments, affect="EDGES")
    for v in part.verts:
        v.co = matrix @ (v.co + Vector([random.uniform(-wobble, wobble) for _ in range(3)]))
    for f in part.faces:
        f.material_index = index
    tmp = bpy.data.meshes.new("tmp")
    part.to_mesh(tmp)
    part.free()
    start = len(bm.faces)
    bm.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)
    bm.faces.ensure_lookup_table()
    for f in bm.faces[start:]:
        f.material_index = index


def lathe(bm, profile, sides, index=0, phase=0.0):
    rings = [[bm.verts.new((r * math.cos(math.tau * (i + phase) / sides), r * math.sin(math.tau * (i + phase) / sides), z)) for i in range(sides)] for r, z in profile]
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            bm.faces.new((a[i], a[(i + 1) % sides], b[(i + 1) % sides], b[i])).material_index = index
    return rings


def shard(bm, base, axis, length, radius, index=0, sides=6):
    rot = axis.normalized().to_track_quat("Z", "Y").to_matrix().to_4x4()
    m = Matrix.Translation(base) @ rot
    jitter = [random.uniform(0.82, 1.15) for _ in range(sides)]
    rings = []
    for z, r in ((-0.15, 0.75), (0.1, 0.95), (0.74, 1.0)):
        rings.append([bm.verts.new(m @ Vector((radius * r * jitter[i] * math.cos(math.tau * i / sides), radius * r * jitter[i] * math.sin(math.tau * i / sides), length * (z + (0.05 * jitter[i] if z > 0.5 else 0))))) for i in range(sides)])
    tip = bm.verts.new(m @ Vector((radius * 0.18, radius * 0.1, length)))
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            bm.faces.new((a[i], a[(i + 1) % sides], b[(i + 1) % sides], b[i])).material_index = index
    for i in range(sides):
        bm.faces.new((rings[-1][i], rings[-1][(i + 1) % sides], tip)).material_index = index


def fountain():
    stone, water, gold = mat("MI_AncientStone", (0.5, 0.5, 0.47)), mat("MI_FountainWater", (0.1, 0.4, 0.5)), mat("MI_AgedGold", (0.6, 0.4, 0.13))
    bm = bmesh.new()
    for r, w, h, n in ((2.55, 0.5, 0.16, 16), (2.30, 0.42, 0.48, 12)):
        z = 0.08 if h < 0.2 else 0.36
        for i in range(n):
            a = math.tau * i / n
            block(bm, (w, math.tau * r / n * 0.985, h), Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((r, 0, z)), 0.035, 0.008)
    for i in range(12):
        a = math.tau * (i + 0.5) / 12
        block(bm, (0.54, math.tau * 2.3 / 12 * 0.99, 0.12), Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((2.3, 0, 0.64)), 0.03, 0.005)
    lathe(bm, [(2.2, 0.1), (0.01, 0.1)], 24)
    lathe(bm, [(0.62, 0.1), (0.62, 0.42), (0.5, 0.5), (0.34, 0.62), (0.26, 0.95), (0.24, 1.3), (0.34, 1.42), (0.75, 1.52), (1.08, 1.68), (1.12, 1.78), (1.02, 1.78), (0.7, 1.66), (0.2, 1.62), (0.17, 1.95), (0.22, 2.02), (0.12, 2.1), (0.01, 2.12)], 16)
    lathe(bm, [(2.1, 0.50), (0.3, 0.50)], 32, 1)
    lathe(bm, [(1.04, 1.74), (0.18, 1.74)], 24, 1)
    for i in range(4):
        a = math.tau * i / 4 + 0.4
        prev = None
        for k in range(9):
            t = k / 8
            r, z = 1.06 + 0.42 * t, 1.75 + 0.10 * t - 1.36 * t * t
            row = [bm.verts.new((r * math.cos(a + s * 0.11), r * math.sin(a + s * 0.11), z)) for s in (-1, 1)]
            if prev:
                bm.faces.new((prev[0], prev[1], row[1], row[0])).material_index = 1
            prev = row
    shard(bm, Vector((0, 0, 2.05)), Vector((0, 0, 1)), 0.55, 0.11, 2, 4)
    return finish("Fountain", bm, [stone, water, gold])


def bridge():
    """9 m span along Y. A separate smooth collision mesh prevents plank-by-plank jitter."""
    wood, log = mat("MI_WoodTrim_Plank", (0.4, 0.22, 0.12)), mat("MI_WoodTrim_Log", (0.28, 0.15, 0.08))
    length, width, rise = 9.0, 2.6, 0.75
    arc = lambda y: rise * (1 - (2 * y / length) ** 2)
    slope = lambda y: -8 * rise * y / length ** 2
    bm = bmesh.new()
    count = 34
    for i in range(count):
        y = -length / 2 + (i + 0.5) * length / count
        m = Matrix.Translation((random.uniform(-0.04, 0.04), y, arc(y) - 0.04)) @ Matrix.Rotation(math.atan(slope(y)), 4, "X") @ Matrix.Rotation(random.uniform(-0.012, 0.012), 4, "Z")
        block(bm, (width + random.uniform(-0.08, 0.08), length / count * 0.93, 0.08), m, 0.012, 0.004, 0)
    for x in (-1.0, 1.0):
        for i in range(10):
            y = -length / 2 + (i + 0.5) * length / 10
            block(bm, (0.22, length / 10 * 1.04, 0.26), Matrix.Translation((x, y, arc(y) - 0.21)) @ Matrix.Rotation(math.atan(slope(y)), 4, "X"), 0.04, 0.0, 1)
    for x in (-1.28, 1.28):
        posts = [-4.3, -2.15, 0, 2.15, 4.3]
        for y in posts:
            block(bm, (0.16, 0.16, 1.35), Matrix.Translation((x, y, arc(y) + 0.42)), 0.025, 0.006, 1)
            block(bm, (0.22, 0.22, 0.07), Matrix.Translation((x, y, arc(y) + 1.12)), 0.02, 0.0, 0)
        for a, b in zip(posts, posts[1:]):
            for h in (0.52, 0.92):
                p, q = Vector((x, a, arc(a) + h)), Vector((x, b, arc(b) + h))
                block(bm, (0.07, (q - p).length, 0.11), Matrix.Translation((p + q) / 2) @ Matrix.Rotation(math.atan2(q.z - p.z, q.y - p.y), 4, "X"), 0.015, 0.004, 0)
    visual = finish("Bridge", bm, [wood, log])
    bm = bmesh.new()
    n = 18
    ys = [-length / 2 - 0.35 + i * (length + 0.7) / n for i in range(n + 1)]
    zs = [max(arc(y), -0.12) for y in ys]
    for x0, x1, low, high in ((-1.3, 1.3, -0.35, 0.0), (-1.36, -1.2, -0.35, 1.1), (1.2, 1.36, -0.35, 1.1)):
        rows = [[bm.verts.new(p) for p in ((x0, y, z + low), (x1, y, z + low), (x1, y, z + high), (x0, y, z + high))] for y, z in zip(ys, zs)]
        for a, b in zip(rows, rows[1:]):
            for i in range(4):
                bm.faces.new((a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]))
        bm.faces.new(rows[0])
        bm.faces.new(rows[-1])
    return [visual, finish("Bridge_Collision", bm, [wood])]


def arch():
    stone, rune = mat("MI_AncientStone", (0.5, 0.5, 0.47)), mat("MI_AetherRune", (0.1, 0.5, 0.8))
    bm = bmesh.new()
    inner, thick, spring = 1.75, 0.75, 2.5
    for side in (-1, 1):
        z = -0.4
        while z < spring - 0.05:
            h = min(random.uniform(0.42, 0.62), spring - z)
            if spring - z - h < 0.2:
                h = spring - z
            block(bm, (thick * random.uniform(0.96, 1.08), 0.95 * random.uniform(0.94, 1.05), h * 0.985), Matrix.Translation((side * (inner + thick / 2), 0, z + h / 2)) @ Matrix.Rotation(random.uniform(-0.03, 0.03), 4, "Z"), 0.05, 0.015)
            z += h
        block(bm, (1.15, 1.3, 0.35), Matrix.Translation((side * (inner + thick / 2), 0, 0.05)), 0.06, 0.02)
        block(bm, (0.98, 1.1, 0.2), Matrix.Translation((side * (inner + thick / 2), 0, spring + 0.02)), 0.04, 0.01)
    n = 13
    for i in range(n):
        a = math.pi * (i + 0.5) / n
        key = i == n // 2
        r = inner + thick / 2 + (0.08 if key else 0)
        m = Matrix.Translation((r * math.cos(a), 0, spring + 0.1 + r * math.sin(a))) @ Matrix.Rotation(-a, 4, "Y")
        block(bm, (thick * (1.25 if key else random.uniform(0.95, 1.06)), 0.9 + (0.14 if key else 0), math.pi * r / n * 0.97), m, 0.045, 0.012)
    for p, s, t in (((-1.0, -1.5, 0.22), 0.55, 0.5), ((-0.2, -2.0, 0.18), 0.5, 1.1), ((3.4, -0.7, 0.25), 0.6, 0.3), ((3.0, 1.4, 0.15), 0.42, 0.9), ((-3.3, 0.9, 0.2), 0.5, 2.0)):
        block(bm, (s * 1.25, s, s * 0.85), Matrix.Translation(p) @ Matrix.Rotation(t, 4, "Z") @ Matrix.Rotation(0.2, 4, "X"), 0.06, 0.02)
    for side in (-1, 1):
        for k in range(4):
            z, x = 0.75 + k * 0.42, side * (inner + thick / 2)
            for tilt, off in ((0.6, -0.055), (-0.6, 0.055)):
                for face in (-1, 1):
                    block(bm, (0.035, 0.03, 0.22), Matrix.Translation((x + off, face * 0.492, z)) @ Matrix.Rotation(tilt * (1 if k % 2 else -1), 4, "Y"), 0.0, 0.0, 1)
    return finish("AncientArch", bm, [stone, rune])


def crystal():
    glow, gold, stone = mat("MI_AetherCrystal", (0.05, 0.35, 0.8)), mat("MI_AgedGold", (0.6, 0.4, 0.13)), mat("MI_AncientStone", (0.5, 0.5, 0.47))
    bm = bmesh.new()
    for x, y, tx, ty, l, r in ((0, 0, 0.05, -0.04, 0.78, 0.105), (0.13, 0.05, 0.42, 0.12, 0.52, 0.075), (-0.12, 0.04, -0.5, 0.1, 0.46, 0.07), (0.03, -0.13, 0.12, -0.55, 0.40, 0.06),
                               (-0.07, -0.1, -0.35, -0.42, 0.30, 0.05), (0.02, 0.14, -0.1, 0.6, 0.34, 0.055), (0.19, -0.07, 0.75, -0.3, 0.26, 0.042)):
        shard(bm, Vector((x, y, 0.06)), Vector((tx, ty, 1)), l, r)
    for i in range(9):
        a = math.tau * i / 9 + 0.3
        shard(bm, Vector((0.15 * math.cos(a), 0.15 * math.sin(a), 0.05)), Vector((math.cos(a) * 0.9, math.sin(a) * 0.9, 1)), random.uniform(0.10, 0.17), 0.016, 1, 4)
    for i in range(7):
        a = math.tau * i / 7
        block(bm, (0.22, 0.18, 0.15), Matrix.Translation((0.25 * math.cos(a), 0.25 * math.sin(a), 0.02)) @ Matrix.Rotation(a * 2.1, 4, "Z"), 0.03, 0.02, 2)
    return finish("AetherShard", bm, [glow, gold, stone], 20)


def landmark():
    """Broken observatory spire with a suspended ring, meant to be read from 250 m away."""
    stone, rune = mat("MI_DistantStone", (0.45, 0.48, 0.52)), mat("MI_AetherRune", (0.1, 0.5, 0.8))
    bm = bmesh.new()
    lathe(bm, [(13, -8), (11.5, 0), (9, 3), (7.2, 5), (6.2, 18), (5.6, 34), (6.6, 36), (6.6, 38.5), (5.2, 39.5), (4.8, 52), (5.8, 54), (5.6, 56.5), (4.2, 57.5), (3.4, 66)], 10)
    for i in range(10):
        a = math.tau * (i + 0.5) / 10
        h = (15, 9, 13, 4, 2, 7, 12, 17, 10, 5)[i]
        block(bm, (0.9, 2.1, h), Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((3.0, 0, 65 + h / 2)) @ Matrix.Rotation(-0.06, 4, "Y"), 0.2, 0.25)
    for i in range(5):
        a = math.tau * i / 5 + 0.3
        for k in range(7):
            t = k / 6
            block(bm, (2.2 - t, 1.5, 4.4), Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((14.5 - 8.6 * t ** 0.6, 0, -2 + 23 * t)) @ Matrix.Rotation(-0.35 + 0.2 * t, 4, "Y"), 0.2, 0.1)
    for i in range(26):
        if i in (4, 5, 6, 15, 21, 22):
            continue
        a = math.tau * i / 26
        tilt = Matrix.Translation((0, 0, 60)) @ Matrix.Rotation(0.28, 4, "X")
        block(bm, (1.5, 2.9, 1.9), tilt @ Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((13, 0, 0)), 0.2, 0.15)
    for i in range(10):
        a = math.tau * (i + 0.5) / 10
        block(bm, (0.15, 0.55, 7), Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((5.65, 0, 26)), 0, 0, 1)
    return finish("DistantSpire", bm, [stone, rune], 30, 0.08)


def mountains():
    """Ring of ranges from 230 m to 900 m. Vertex colours: R snow, G forest."""
    bm = bmesh.new()
    sides, rings = 220, 34
    layers = [(rng.random(4) * math.tau, k) for k in (3, 5, 9, 17, 31, 53)]

    def ridged(a, r):
        total, amp = 0.0, 1.0
        for ph, k in layers:
            v = math.sin(a * k + ph[0] + r * 0.004 * k * 0.4) * math.cos(r * 0.0035 * k + ph[1] + math.sin(a * (k - 2) + ph[2]) * 0.8)
            total += (1 - abs(v)) ** 2 * amp
            amp *= 0.52
        return total / 2.1
    grid = []
    for j in range(rings + 1):
        t = j / rings
        r = 230 + 670 * t ** 1.25
        row = []
        for i in range(sides):
            a = math.tau * i / sides
            rr = r * (1 + 0.04 * math.sin(a * 7 + j))
            envelope = smooth(0.0, 0.55, np.array(t)) * (1 - 0.35 * smooth(0.75, 1.0, np.array(t)))
            foot = 26 * math.sin(min(1, t * 5) * math.pi / 2)
            h = -14 + foot * ridged(a * 2, r) + envelope * 265 * ridged(a, r) ** 1.5
            row.append(bm.verts.new((rr * math.cos(a), rr * math.sin(a), float(h))))
        grid.append(row)
    col = bm.loops.layers.color.new("Col")
    for j in range(rings):
        for i in range(sides):
            bm.faces.new((grid[j][i], grid[j][(i + 1) % sides], grid[j + 1][(i + 1) % sides], grid[j + 1][i]))
    bm.normal_update()
    for f in bm.faces:
        for l in f.loops:
            z, up = l.vert.co.z, l.vert.normal.z
            snow = max(0, min(1, (z - 135) / 50)) * max(0, min(1, (abs(up) - 0.35) * 4))
            forest = max(0, min(1, (85 - z) / 45)) * max(0, min(1, (abs(up) - 0.45) * 4))
            l[col] = (snow, forest, 0, 1)
    return finish("Mountains", bm, [mat("MI_Mountains", (0.4, 0.45, 0.5))], 60, 0.02)


def export(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"{MODELS}/{name}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL", mesh_smooth_type="FACE", use_tspace=False, colors_type="LINEAR", bake_space_transform=True)
    print("KIT", name, sum(len(o.data.polygons) for o in objects))


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    textures()
    kit = {"Fountain": [fountain()], "Bridge": bridge(), "AncientArch": [arch()], "AetherShard": [crystal()], "DistantSpire": [landmark()], "Mountains": [mountains()]}
    for name, objects in kit.items():
        export(objects, name)
    # Contact sheet with the real textures for review.
    for name, tex in (("MI_AncientStone", "T_Ground_Rock"),):
        m = bpy.data.materials[name]
        node = m.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images[tex]
        m.node_tree.links.new(node.outputs[0], next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"])
    kit["Bridge"][1].hide_render = True
    kit["Mountains"][0].location = (0, 900, -25)
    for name, loc, scale in (("Fountain", (-5, 0, 0), 1), ("Bridge", (1, 3, 0), 1), ("AncientArch", (7, 1, 0.3), 1), ("AetherShard", (3.2, -4, 0), 1.6), ("DistantSpire", (-40, 150, 5), 1)):
        kit[name][0].location, kit[name][0].scale = loc, (scale,) * 3
    kit["Bridge"][0].rotation_euler = (0, 0, 1.0)
    ground = bpy.data.meshes.new("g")
    ground.from_pydata([(-60, -20, 0), (60, -20, 0), (60, 120, 0), (-60, 120, 0)], [], [(0, 1, 2, 3)])
    g = bpy.data.objects.new("g", ground)
    ground.materials.append(mat("ground", (0.12, 0.2, 0.06)))
    sc = bpy.context.scene
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
    sun.data.energy, sun.rotation_euler = 4, (0.95, 0.1, -0.7)
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    cam.data.clip_end = 3000
    cam.location, cam.rotation_euler = (1.5, -13, 4), (1.42, 0, 0)
    for o in (g, sun, cam):
        sc.collection.objects.link(o)
    sc.camera = cam
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.45, 0.6, 0.85, 1)
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = 1600, 900
    sc.render.filepath = PREVIEW
    bpy.ops.render.render(write_still=True)


main()
