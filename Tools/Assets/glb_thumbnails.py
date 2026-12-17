# Blender (background): one 320 px thumbnail per GLB, to identify Tripo files with opaque names.
# Usage: blender -b --factory-startup -P Tools/Assets/glb_thumbnails.py -- <list.tsv: id<TAB>path> <out dir>
import bpy, sys, os, math
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
listing, out = args[0], args[1]
os.makedirs(out, exist_ok=True)
scene = bpy.context.scene
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "TEXTURE"
scene.render.resolution_x = scene.render.resolution_y = 320
scene.render.film_transparent = False
scene.world = bpy.data.worlds.new("w") if scene.world is None else scene.world

for line in open(listing, encoding="utf-8"):
    ident, path = line.rstrip("\n").split("\t")
    target = os.path.join(out, ident.replace("/", "__") + ".png")
    if os.path.exists(target):
        continue
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.textures, bpy.data.cameras):
        for b in list(coll):
            coll.remove(b)
    try:
        bpy.ops.import_scene.gltf(filepath=path)
    except Exception as e:
        print("FAIL", ident, e)
        continue
    pts = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == "MESH" for c in o.bound_box]
    if not pts:
        continue
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    centre, radius = (lo + hi) / 2, max((hi - lo).length / 2, 1e-3)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scene.collection.objects.link(cam)
    direction = Vector((0.9, -1.3, 0.7)).normalized()
    cam.location = centre + direction * radius * 3.0
    cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 50
    cam.data.clip_end = radius * 20
    scene.camera = cam
    scene.render.filepath = target
    bpy.ops.render.render(write_still=True)
    print("OK", ident, "%.2f %.2f %.2f" % tuple(hi - lo))
