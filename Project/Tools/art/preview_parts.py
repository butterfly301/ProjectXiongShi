"""Render part candidates as a labelled lineup. Headless, EEVEE, palette material.

Usage:
  blender -b -P preview_parts.py -- out.png spec.json
spec:
  {"w":1200,"h":600,"ortho":3.0,"camz":0.95,"view":"front",
   "figures":[{"parts":["Body/Body_010.fbx", ...], "label":"A"}]}
"""
import bpy, sys, json, os, math
from mathutils import Matrix

argv = sys.argv[sys.argv.index("--") + 1:]
out_path, spec_path = argv[0], argv[1]
spec = json.load(open(spec_path, encoding="utf-8"))

PACK = "E:/1FairyOnTheTree/CampusRunSimulator/Project/Client/Assets/ithappy/Creative_Characters_FREE"
MESH = PACK + "/Meshes"
TEX = PACK + "/Textures/Textures.png"

bpy.ops.wm.read_factory_settings(use_empty=True)

palette = bpy.data.materials.new("Palette")
palette.use_nodes = True
nt = palette.node_tree
tex = nt.nodes.new("ShaderNodeTexImage")
tex.image = bpy.data.images.load(TEX)
nt.links.new(tex.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
nt.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.85

flat = bpy.data.materials.new("Flat")
flat.use_nodes = True
flat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.075, 0.105, 0.19, 1)
flat.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.8

boot = bpy.data.materials.new("Boot")
boot.use_nodes = True
boot.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.030, 0.032, 0.038, 1)
boot.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.6

navy = bpy.data.materials.new("Navy")
navy.use_nodes = True
navy.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.090, 0.125, 0.215, 1)
navy.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.55

pants = bpy.data.materials.new("Pants")
pants.use_nodes = True
pants.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.045, 0.060, 0.110, 1)
pants.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.5

MATS = {"palette": palette, "flat": flat, "boot": boot, "navy2": navy, "pants": pants}


def load(p):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=p, use_anim=False)
    return [o for o in bpy.data.objects if o not in before]


for idx, fig in enumerate(spec["figures"]):
    dx = idx * float(spec.get("gap", 0.9))
    for entry in fig["parts"]:
        if isinstance(entry, str):
            part, mat_key = entry, ("flat" if fig.get("flat") else "palette")
        else:
            part, mat_key = entry[0], entry[1]
        path = part if os.path.isabs(part) else os.path.join(MESH, part)
        for o in load(path):
            if o.type != "MESH":
                continue
            o.data.materials.clear()
            o.data.materials.append(MATS[mat_key])
            o.location.x += dx

sun = bpy.data.lights.new("Sun", type="SUN")
sun.energy = 4.0
so = bpy.data.objects.new("Sun", sun)
bpy.context.collection.objects.link(so)
so.rotation_euler = (math.radians(55), 0, math.radians(-40))

world = bpy.data.worlds.new("W")
bpy.context.scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.85, 0.86, 0.88, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 1.2

cd = bpy.data.cameras.new("Cam")
cd.type = "ORTHO"
cd.ortho_scale = spec.get("ortho", 3.0)
cam = bpy.data.objects.new("Cam", cd)
bpy.context.collection.objects.link(cam)
bpy.context.scene.camera = cam
sc = bpy.context.scene
try:
    sc.render.engine = "BLENDER_EEVEE_NEXT"
except Exception:
    sc.render.engine = "BLENDER_EEVEE"
sc.render.resolution_x = spec.get("w", 1200)
sc.render.resolution_y = spec.get("h", 600)
cx = (len(spec["figures"]) - 1) * float(spec.get("gap", 0.9)) / 2
cz = spec.get("camz", 0.95)
if spec.get("view") == "back":
    cam.location = (cx, 6, cz)
    cam.rotation_euler = (math.radians(90), 0, math.radians(180))
else:
    cam.location = (cx, -6, cz)
    cam.rotation_euler = (math.radians(90), 0, 0)
sc.render.filepath = out_path
bpy.ops.render.render(write_still=True)
print("RENDERED", out_path)
