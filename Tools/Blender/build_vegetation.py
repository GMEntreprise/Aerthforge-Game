# Game-ready vegetation for phase 2.8, built on CC0 Poly Haven foliage atlases.
#   blender -b --python Tools/Blender/build_vegetation.py -- <Assets/Aetherforge/Content>
#
# The atlases (fir twigs, broadleaf sprigs, grass clumps, fern fronds) are photographed; the plants are assembled
# here from cards cut out of them, the way game foliage is made: a few hundred quads per tree instead of the
# millions of the film-resolution source models. Each tree has two levels of detail (_LOD0, _LOD1), which Unity
# turns into a LOD group, and spherical normals so that a crown shades as one volume.
#
# Material names are those of Aetherforge.EditorTools.MaterialLibrary: MI_FirBark, MI_FirTwig, MI_BroadBark,
# MI_BroadLeaves, MI_GrassClump, MI_Fern.
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix

OUT = sys.argv[-1] + "/Environments/Vegetation"
ATLAS = 512.0  # the rectangles below were measured on the atlases scaled to 512 px


def rect(x, y, w, h):
    """Pixel rectangle (top-left origin, 512 px atlas) to UV corners (u0, v0, u1, v1), base at v0."""
    return (x / ATLAS, 1 - (y + h) / ATLAS, (x + w) / ATLAS, 1 - y / ATLAS)


FIR_TWIGS = [rect(157, 208, 171, 189), rect(326, 232, 164, 193), rect(334, 22, 145, 167), rect(97, 24, 122, 136)]
LEAF_SPRIGS = [rect(0, 0, 235, 250), rect(0, 250, 235, 250), rect(205, 0, 235, 330)]
GRASS_CLUMPS = [rect(106, 383, 148, 80), rect(302, 388, 166, 54), rect(128, 456, 126, 56), rect(306, 442, 98, 70), rect(17, 446, 80, 66)]
# Wildflowers: pale star flowers (flower_empodium) and yellow button flowers (flower_stinkkruid).
STAR_HEADS = [rect(298, 264, 89, 94), rect(300, 385, 86, 94)]
STAR_LEAVES = [rect(305, 60, 22, 184), rect(328, 59, 22, 184), rect(247, 78, 47, 161)]
BUTTON_HEADS = [rect(163, 240, 51, 52), rect(252, 240, 46, 49), rect(358, 248, 43, 44)]
BUTTON_LEAVES = [rect(13, 428, 121, 68), rect(404, 420, 86, 92)]
FERN_FRONDS = [rect(161, 13, 72, 378), rect(45, 57, 75, 429), rect(366, 56, 62, 403)]


class Builder:
    """Collects quads and tubes for one mesh, with UVs, material slots and custom normals."""

    def __init__(self, materials):
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.materials = materials
        self.normals = {}  # loop index order is lost by bmesh; store per vertex instead

    def card(self, base, along, across, uvs, slot, centre=None, bend=0.0, segments=3, sideways=False):
        """A quad strip from `base` along `along`, `across` wide, drooping by `bend` at its tip.
        `sideways` lays the texture's length along u instead of v (for horizontal strips in an atlas)."""
        u0, v0, u1, v1 = uvs
        verts = []
        for s in range(segments + 1):
            t = s / segments
            spine = base + along * t + Vector((0, 0, -bend * t * t))
            for side in (-0.5, 0.5):
                v = self.bm.verts.new(spine + across * side)
                uv = (u0 + (u1 - u0) * t, v0 + (v1 - v0) * (side + 0.5)) if sideways else (u0 + (u1 - u0) * (side + 0.5), v0 + (v1 - v0) * t)
                verts.append((v, uv))
                if centre is not None:
                    self.normals[v] = (v.co - centre).normalized()
        for s in range(segments):
            quad = [verts[s * 2], verts[s * 2 + 1], verts[s * 2 + 3], verts[s * 2 + 2]]
            f = self.bm.faces.new([q[0] for q in quad])
            f.material_index = slot
            f.smooth = True
            for loop, (_, uv) in zip(f.loops, quad):
                loop[self.uv].uv = uv

    def tube(self, start, end, r0, r1, slot, sides=7, v_scale=1.0):
        axis = end - start
        length = axis.length
        z = axis.normalized()
        x = z.orthogonal().normalized()
        y = z.cross(x)
        rings = []
        for k, (p, r) in enumerate(((start, r0), (end, r1))):
            ring = []
            for i in range(sides + 1):
                a = math.tau * i / sides
                v = self.bm.verts.new(p + (x * math.cos(a) + y * math.sin(a)) * r)
                ring.append((v, (i / sides, k * length * v_scale)))
            rings.append(ring)
        for i in range(sides):
            quad = [rings[0][i], rings[0][i + 1], rings[1][i + 1], rings[1][i]]
            f = self.bm.faces.new([q[0] for q in quad])
            f.material_index = slot
            f.smooth = True
            for loop, (_, uv) in zip(f.loops, quad):
                loop[self.uv].uv = uv

    def finish(self, name, collection):
        mesh = bpy.data.meshes.new(name)
        self.bm.to_mesh(mesh)
        for m in self.materials:
            mesh.materials.append(bpy.data.materials.get(m) or bpy.data.materials.new(m))
        obj = bpy.data.objects.new(name, mesh)
        collection.objects.link(obj)
        if self.normals:
            index = {v.index: n for v, n in self.normals.items()}
            custom = []
            for loop in mesh.loops:
                n = index.get(loop.vertex_index)
                custom.append(n if n is not None else mesh.vertices[loop.vertex_index].normal)
            mesh.normals_split_custom_set(custom)
        self.bm.free()
        return obj


def conifer(name, rng, height, collection):
    for lod, keep, scale in (("LOD0", 1.0, 1.0), ("LOD1", 0.38, 1.45)):
        r = random.Random(rng)
        b = Builder(["MI_FirBark", "MI_FirTwig"])
        radius = 0.018 * height + 0.05
        b.tube(Vector((0, 0, -0.3)), Vector((0, 0, height)), radius, 0.03, 0, sides=8 if lod == "LOD0" else 5, v_scale=0.5)
        crown_base = height * r.uniform(0.12, 0.2)
        reach = height * r.uniform(0.24, 0.3)
        h = crown_base
        whorl = 0
        while h < height - 0.3:
            t = (h - crown_base) / (height - crown_base)
            length = reach * (1 - t) ** 0.95 + 0.35
            centre = Vector((0, 0, h + length * 0.25))
            branches = r.randint(5, 7)
            for i in range(branches):
                a = whorl * 2.39996 + math.tau * i / branches + r.uniform(-0.25, 0.25)
                d = Vector((math.cos(a), math.sin(a), -0.10 - 0.18 * (1 - t) + r.uniform(-0.05, 0.05))).normalized()
                cards = max(1, round(length / 0.8))
                side = d.cross(Vector((0, 0, 1))).normalized()
                for c in range(cards):
                    if r.random() > keep:
                        continue
                    start = Vector((0, 0, h)) + d * (c * length / cards)
                    size = min(1.6, length / cards + 0.6) * scale * r.uniform(0.9, 1.15)
                    # Two crossed cards per twig: flat-ish for the silhouette from below, tilted for volume.
                    for roll in (r.uniform(-0.35, 0.35), r.uniform(0.9, 1.3) * r.choice((-1, 1))):
                        across = (side * math.cos(roll) + Vector((0, 0, 1)) * math.sin(roll)) * size * 1.0
                        b.card(start, d * size, across, r.choice(FIR_TWIGS), 1, centre=centre, bend=0.12 * size)
                        if lod == "LOD1":
                            break
            h += r.uniform(0.38, 0.5) * (1.25 if lod == "LOD1" else 1.0)
            whorl += 1
        for i in range(3):  # the leader at the top
            a = math.tau * i / 3
            across = Vector((math.cos(a), math.sin(a), 0)) * 0.6
            b.card(Vector((0, 0, height - 1.2)), Vector((0, 0, 1.6)), across, FIR_TWIGS[2], 1, centre=Vector((0, 0, height - 2)))
        b.finish(f"{name}_{lod}", collection)


def broadleaf(name, rng, height, collection):
    for lod, keep, scale in (("LOD0", 1.0, 1.0), ("LOD1", 0.4, 1.4)):
        r = random.Random(rng)
        b = Builder(["MI_BroadBark", "MI_BroadLeaves"])
        trunk_top = height * r.uniform(0.38, 0.48)
        radius = 0.02 * height + 0.08
        lean = Vector((r.uniform(-0.3, 0.3), r.uniform(-0.3, 0.3), 0))
        top = Vector((0, 0, trunk_top)) + lean
        b.tube(Vector((0, 0, -0.3)), top, radius, radius * 0.7, 0, sides=8 if lod == "LOD0" else 5, v_scale=0.4)
        crown = Vector((0, 0, height * 0.66)) + lean
        crown_r = height * r.uniform(0.3, 0.36)
        limbs = r.randint(5, 7)
        for i in range(limbs):
            a = math.tau * i / limbs + r.uniform(-0.3, 0.3)
            d = Vector((math.cos(a) * 0.75, math.sin(a) * 0.75, r.uniform(0.55, 0.95))).normalized()
            end = top + d * crown_r * r.uniform(0.8, 1.1)
            b.tube(top, end, radius * 0.6, radius * 0.18, 0, sides=5, v_scale=0.4)
            sprigs = int(34 * keep)
            for _ in range(sprigs):
                # Sprigs fill the crown's shell around each limb's end.
                p = end + Vector((r.gauss(0, 0.8), r.gauss(0, 0.8), r.gauss(0, 0.6))) * crown_r * 0.45
                out = (p - crown)
                if out.length < 1e-3:
                    continue
                out.normalize()
                tangent = out.cross(Vector((0, 0, 1)))
                if tangent.length < 0.1:
                    tangent = Vector((1, 0, 0))
                tangent.normalize()
                size = r.uniform(1.0, 1.5) * scale
                along = (out * 0.6 + Vector((0, 0, -0.35)) + tangent * r.uniform(-0.5, 0.5)).normalized() * size
                across = tangent * size * 0.95
                b.card(p - along * 0.4, along, across, r.choice(LEAF_SPRIGS), 1, centre=crown, bend=0.1)
        b.finish(f"{name}_{lod}", collection)


def shrub(name, rng, collection):
    """A low leafy bush: sprigs over a half-buried dome, no visible trunk."""
    r = random.Random(rng)
    b = Builder(["MI_BroadLeaves"])
    radius = r.uniform(0.7, 1.0)
    centre = Vector((0, 0, radius * 0.35))
    for _ in range(46):
        a = r.uniform(0, math.tau)
        up = r.uniform(0.05, 1.0)
        out = Vector((math.cos(a) * math.sqrt(1 - up * up), math.sin(a) * math.sqrt(1 - up * up), up))
        p = centre + out * radius * r.uniform(0.55, 1.0)
        tangent = out.cross(Vector((0, 0, 1)))
        tangent = tangent.normalized() if tangent.length > 0.1 else Vector((1, 0, 0))
        size = r.uniform(0.55, 0.8)
        along = (out * 0.5 + Vector((0, 0, 0.25)) + tangent * r.uniform(-0.6, 0.6)).normalized() * size
        b.card(p - along * 0.5, along, tangent * size * 0.95, r.choice(LEAF_SPRIGS), 0, centre=centre, bend=0.05, segments=2)
    b.finish(name, collection)


def wildflower(name, rng, material, heads, leaves, stem, sideways, head_size, collection, stems=5):
    """A small clump: narrow leaves at the base, thin stems each carrying a photographed flower head."""
    r = random.Random(rng)
    b = Builder([material])
    centre = Vector((0, 0, 0.1))
    for i in range(6):
        a = math.tau * i / 6 + r.uniform(-0.3, 0.3)
        d = Vector((math.cos(a) * 0.35, math.sin(a) * 0.35, 1)).normalized()
        u = r.choice(leaves)
        h = r.uniform(0.14, 0.24)
        aspect = (u[2] - u[0]) / (u[3] - u[1])
        side = Vector((-math.sin(a), math.cos(a), 0))
        b.card(Vector((0, 0, -0.01)), d * h, side * max(h * aspect, 0.03), u, 0, centre=centre, bend=h * 0.4, segments=2)
    for i in range(stems):
        a = r.uniform(0, math.tau)
        lean = Vector((math.cos(a), math.sin(a), 0)) * r.uniform(0.04, 0.12)
        top = Vector((0, 0, r.uniform(0.26, 0.46))) + lean
        # The stem: a sliver of the leaf atlas, edge-on from two sides.
        for k in (0, 1):
            side = Vector((math.cos(a + k * math.pi / 2), math.sin(a + k * math.pi / 2), 0)) * 0.006
            b.card(Vector((0, 0, 0)), top, side, stem, 0, segments=1, sideways=sideways)
        # The head faces the sky, tilted a little towards its lean.
        size = head_size * r.uniform(0.85, 1.2)
        tilt = lean.normalized() * 0.35 if lean.length > 0 else Vector((0, 0, 0))
        face = (Vector((0, 0, 1)) + tilt).normalized()
        x = face.cross(Vector((1, 0, 0)))
        x = x.normalized() if x.length > 0.1 else Vector((0, 1, 0))
        y = face.cross(x)
        u = r.choice(heads)
        b.card(top - y * size * 0.5, y * size, x * size, u, 0, segments=1)
    b.finish(name, collection)


def grass(name, rng, collection):
    r = random.Random(rng)
    b = Builder(["MI_GrassClump"])
    for i in range(3):
        a = math.pi * i / 3 + r.uniform(-0.2, 0.2)
        u = r.choice(GRASS_CLUMPS)
        aspect = (u[2] - u[0]) / (u[3] - u[1])
        h = r.uniform(0.32, 0.45)
        across = Vector((math.cos(a), math.sin(a), 0)) * h * aspect
        b.card(Vector((r.uniform(-0.08, 0.08), r.uniform(-0.08, 0.08), -0.02)), Vector((0, 0, h)), across, u, 0, segments=1)
    b.finish(name, collection)


def fern(name, rng, collection):
    r = random.Random(rng)
    b = Builder(["MI_Fern"])
    fronds = r.randint(7, 10)
    centre = Vector((0, 0, 0.25))
    for i in range(fronds):
        a = math.tau * i / fronds + r.uniform(-0.2, 0.2)
        d = Vector((math.cos(a), math.sin(a), r.uniform(0.9, 1.5))).normalized()
        length = r.uniform(0.6, 0.85)
        side = Vector((-math.sin(a), math.cos(a), 0))
        b.card(Vector((0, 0, 0)), d * length, side * length * 0.22, r.choice(FERN_FRONDS), 0, centre=centre, bend=length * 0.35, segments=4)
    b.finish(name, collection)


def export(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             mesh_smooth_type="FACE", use_tspace=False, bake_space_transform=True)
    print("VEGETATION", name, sum(len(o.data.polygons) for o in objects), "faces")


def main():
    import os
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene.collection
    plants = []
    for i, height in enumerate((13.0, 16.5, 11.0, 19.0)):
        c = bpy.data.collections.new(f"Conifer_{i + 1}")
        scene.children.link(c)
        conifer(f"Conifer_{i + 1}", 100 + i, height, c)
        plants.append(c)
    for i, height in enumerate((9.0, 11.5, 7.5)):
        c = bpy.data.collections.new(f"Broadleaf_{i + 1}")
        scene.children.link(c)
        broadleaf(f"Broadleaf_{i + 1}", 200 + i, height, c)
        plants.append(c)
    for i in range(2):
        c = bpy.data.collections.new(f"Shrub_{i + 1}")
        scene.children.link(c)
        shrub(f"Shrub_{i + 1}", 500 + i, c)
        plants.append(c)
    star_stem = rect(312, 80, 8, 150)    # middle of a narrow leaf
    button_stem = rect(5, 268, 60, 6)    # a horizontal stalk in the atlas
    for i, (material, heads, leaves, stem, sideways, size) in enumerate((("MI_WildflowerStar", STAR_HEADS, STAR_LEAVES, star_stem, False, 0.06),
                                                                         ("MI_WildflowerButton", BUTTON_HEADS, BUTTON_LEAVES, button_stem, True, 0.035))):
        c = bpy.data.collections.new(f"Wildflower_{i + 1}")
        scene.children.link(c)
        wildflower(f"Wildflower_{i + 1}", 600 + i, material, heads, leaves, stem, sideways, size, c, stems=5 if i == 0 else 8)
        plants.append(c)
    for i in range(3):
        c = bpy.data.collections.new(f"GrassClump_{i + 1}")
        scene.children.link(c)
        grass(f"GrassClump_{i + 1}", 300 + i, c)
        plants.append(c)
    for i in range(2):
        c = bpy.data.collections.new(f"Fern_{i + 1}")
        scene.children.link(c)
        fern(f"Fern_{i + 1}", 400 + i, c)
        plants.append(c)
    for c in plants:
        export(list(c.objects), c.name)


main()
