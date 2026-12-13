"""Renders one transparent icon per wearable item, from the very meshes the character wears.
Usage: blender -b -P build_icons.py -- <content dir>"""
import bpy, math, sys
from mathutils import Vector

OUT = sys.argv[-1]
SRC = OUT + "/Characters/Player/"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC + "Body_Male.fbx")
scene = bpy.context.scene
srgb = lambda h: tuple((((int(h[i:i + 2], 16) / 255) + 0.055) / 1.055) ** 2.4 for i in (1, 3, 5))
BLUE, LEATHER, LINEN, TAN = "#5491FF", "#9B6C42", "#C1B58F", "#7F5228"
ITEMS = {  # icon: parts, primary, secondary, texture set, view yaw, pitch
    "Apprentice_Torso": (["Apprentice_Torso"], BLUE, LEATHER, "T_Ranger", 25, 8),
    "Apprentice_Legs": (["Apprentice_Legs"], LEATHER, LEATHER, "T_Ranger", 25, 4),
    "Apprentice_Feet": (["Apprentice_Feet"], BLUE, LEATHER, "T_Ranger", 60, 18),
    "Artisan_Torso": (["Artisan_Torso"], LINEN, TAN, "T_Peasant", 25, 8),
    "Artisan_Legs": (["Artisan_Legs"], LINEN, TAN, "T_Peasant", 25, 4),
    "Artisan_Feet": (["Artisan_Feet"], LINEN, TAN, "T_Peasant", 60, 18),
    "Gloves": (["Gloves"], BLUE, LEATHER, "T_Ranger", 30, 25),
    "Hood": (["Hood"], BLUE, LEATHER, "T_Ranger", 35, 8),
    "Scarf_Traveler": (["Scarf_Traveler"], "#B5562F", "#B5562F", None, 20, 14),
    "Scarf_Brumeval": (["Scarf_Brumeval"], "#3E6FB8", "#3E6FB8", None, 20, 14),
    "Satchel": (["Satchel"], "#7A4F31", "#7A4F31", None, 60, 12),
}
engine = scene.render
engine.engine = "BLENDER_EEVEE"
engine.film_transparent = True
engine.resolution_x = engine.resolution_y = 256
scene.view_settings.view_transform = "Standard"
world = scene.world = bpy.data.worlds.new("w")
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.62, 0.75, 1)
for energy, rot in ((4.0, (0.8, 0.1, 0.7)), (1.6, (1.2, 0, -2.2))):
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = energy
    sun.rotation_euler = rot
    scene.collection.objects.link(sun)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
cam.data.type = "ORTHO"
scene.collection.objects.link(cam)
scene.camera = cam


def image(name, data=False):
    i = bpy.data.images.load(SRC + "Textures/" + name + ".png", check_existing=True)
    if data:
        i.colorspace_settings.name = "Non-Color"
    return i


def material(primary, secondary, textures):
    m = bpy.data.materials.new("icon")
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    shade = n["Principled BSDF"]
    shade.inputs["Roughness"].default_value = 0.8

    def texture(name, data=False):
        t = n.new("ShaderNodeTexImage")
        t.image = image(name, data)
        return t

    def mix(kind, a, b, factor=None):
        x = n.new("ShaderNodeMix")
        x.data_type, x.blend_type = "RGBA", kind
        x.inputs[0].default_value = 1
        if factor is not None:
            l.new(factor, x.inputs[0])
        for socket, value in ((x.inputs[6], a), (x.inputs[7], b)):
            if isinstance(value, tuple):
                socket.default_value = (*value, 1)
            else:
                l.new(value, socket)
        return x.outputs[2]
    base = texture((textures or "T_Scarf") + "_BaseColor").outputs[0]
    if textures:
        mask = n.new("ShaderNodeSeparateColor")
        l.new(texture(textures + "_Mask", True).outputs[0], mask.inputs[0])
        tint = mix("MIX", (1.0, 1.0, 1.0), srgb(primary), mask.outputs[0])
        tint = mix("MIX", tint, srgb(secondary), mask.outputs[1])
        l.new(mix("MULTIPLY", base, tint), shade.inputs["Base Color"])
    else:
        l.new(mix("MULTIPLY", base, srgb(primary)), shade.inputs["Base Color"])
    return m


gold = bpy.data.materials.new("gold")
gold.use_nodes = True
gold.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (*srgb("#D9AD58"), 1)
gold.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.35
meshes = {o.name: o for o in bpy.data.objects if o.type == "MESH"}
for name, (parts, primary, secondary, textures, yaw, pitch) in ITEMS.items():
    for o in meshes.values():
        o.hide_render = o.name not in parts
    shown = [meshes[p] for p in parts]
    cloth = material(primary, secondary, textures)
    points = []
    for o in shown:
        for slot in o.material_slots:
            slot.material = gold if "Gold" in slot.material.name or slot.material is gold else cloth
        points += [o.matrix_world @ v.co for v in o.data.vertices]
    if name == "Gloves":  # One glove reads better than two tiny ones.
        shown_x = [p for p in points if p.x > 0]
        points = shown_x
    lo = Vector([min(p[i] for p in points) for i in range(3)])
    hi = Vector([max(p[i] for p in points) for i in range(3)])
    centre = (lo + hi) / 2
    a, b = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b)))
    cam.location = centre + d * 4
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    inverse = cam.rotation_euler.to_matrix().inverted()
    flat = [inverse @ (p - centre) for p in points]
    x0, x1, y0, y1 = min(p.x for p in flat), max(p.x for p in flat), min(p.y for p in flat), max(p.y for p in flat)
    cam.location += cam.rotation_euler.to_matrix() @ Vector(((x0 + x1) / 2, (y0 + y1) / 2, 0))
    cam.data.ortho_scale = max(x1 - x0, y1 - y0) * 1.12
    engine.filepath = f"{OUT}/Icons/Icon_{name}.png"
    bpy.ops.render.render(write_still=True)
print("ICONS", len(ITEMS))
