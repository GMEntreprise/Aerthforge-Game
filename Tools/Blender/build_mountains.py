# Distant ranges around the valley, for phase 2.8: ridged multifractal relief with a warped domain, so that the
# summits read as eroded crests rather than cones. Replaces the ring made by build_world_kit.py.
#   blender -b --python Tools/Blender/build_mountains.py -- <Assets/Aetherforge/Content>
# Vertex colours: R snow, G forest (read by the Aetherforge/Mountains shader).
import bpy, bmesh, math, sys
from mathutils import Vector, noise

OUT = sys.argv[-1]
MODEL = OUT + "/Environments/Models/Mountains.fbx"
SIDES, RINGS = 640, 96
NEAR, FAR = 230.0, 1000.0


def smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def height(x, y, t):
    p = Vector((x, y, 0.0)) * 0.0024
    warp = Vector((noise.noise(p * 0.7 + Vector((3.1, 0, 0))), noise.noise(p * 0.7 + Vector((0, 7.7, 0))), 0.0)) * 1.4
    q = p + warp
    ridges = noise.ridged_multi_fractal(q, 0.95, 2.1, 7, 1.0, 2.2, noise_basis="PERLIN_ORIGINAL")
    hills = noise.fractal(p * 3.0, 0.6, 2.0, 5, noise_basis="PERLIN_ORIGINAL")
    envelope = smooth(0.0, 0.45, t) * (1 - 0.3 * smooth(0.8, 1.0, t))
    foot = 22 * smooth(0.0, 0.2, t)
    return -14 + foot * (0.6 + 0.4 * hills) + envelope * (95 * max(ridges, 0.0) ** 1.6 + 18 * hills)


def build():
    bm = bmesh.new()
    grid = []
    for j in range(RINGS + 1):
        t = j / RINGS
        r = NEAR + (FAR - NEAR) * t ** 1.35
        row = []
        for i in range(SIDES):
            a = math.tau * i / SIDES
            rr = r * (1 + 0.03 * math.sin(a * 5 + j * 0.3))
            x, y = rr * math.cos(a), rr * math.sin(a)
            row.append(bm.verts.new((x, y, height(x, y, t))))
        grid.append(row)
    for j in range(RINGS):
        for i in range(SIDES):
            bm.faces.new((grid[j][i], grid[j][(i + 1) % SIDES], grid[j + 1][(i + 1) % SIDES], grid[j + 1][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    col = bm.loops.layers.color.new("Col")
    for f in bm.faces:
        f.smooth = True
        for l in f.loops:
            z, up = l.vert.co.z, l.vert.normal.z
            snow = smooth(150, 205, z) * smooth(0.45, 0.75, abs(up))
            forest = smooth(110, 40, z) * smooth(0.55, 0.8, abs(up))
            l[col] = (snow, forest, 0, 1)
    mesh = bpy.data.meshes.new("Mountains")
    bm.to_mesh(mesh)
    mat = bpy.data.materials.new("MI_Mountains")
    mesh.materials.append(mat)
    obj = bpy.data.objects.new("Mountains", mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    obj = build()
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=MODEL, use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             mesh_smooth_type="FACE", use_tspace=False, colors_type="LINEAR", bake_space_transform=True)
    print("MOUNTAINS", len(obj.data.polygons), "faces, highest", max(v.co.z for v in obj.data.vertices))


main()
