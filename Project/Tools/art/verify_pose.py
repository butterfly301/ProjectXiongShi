"""把导出的角色 FBX 重新导入，套上现有动画片段，渲染中途帧核对骨架与蒙皮。

用法：
    blender -b -P verify_pose.py -- <角色名> <片段名> <帧> <输出png>

角色名对应 Project/ArtSource/NPC/<名>.fbx（仅供预览的 FBX 归档）。
"""

import bpy
import math
import sys

ROOT = "E:/1FairyOnTheTree/CampusRunSimulator/Project/Client/Assets"
SRC = "E:/1FairyOnTheTree/CampusRunSimulator/Project/ArtSource/NPC"
ANIM_FBX = ROOT + "/ithappy/Creative_Characters_FREE/Animations/Animation_Mesh/Aminset_Basic.fbx"

argv = sys.argv[sys.argv.index("--") + 1:]
name, clip, frame, out = argv[0], argv[1], int(argv[2]), argv[3]

bpy.ops.wm.read_factory_settings(use_empty=True)

# 角色本体
bpy.ops.import_scene.fbx(filepath=SRC + "/" + name + ".fbx", use_anim=False)
arm = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
print("ROLE", name, "bones", len(arm.data.bones), "meshes", len(meshes))

# 调色板材质（重新导入的 FBX 自带材质，这里只补贴图，避免渲染成白模）
tex_path = ROOT + "/ithappy/Creative_Characters_FREE/Textures/Textures.png"
for mat in bpy.data.materials:
    if mat.name.startswith("CampusColor") and not any(n.type == "TEX_IMAGE" for n in mat.node_tree.nodes):
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        node = mat.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = bpy.data.images.load(tex_path)
        if bsdf:
            mat.node_tree.links.new(node.outputs["Color"], bsdf.inputs["Base Color"])

# 动画片段
bpy.ops.import_scene.fbx(filepath=ANIM_FBX, use_anim=True)
acts = {a.name.split("|")[-1]: a for a in bpy.data.actions}
print("CLIPS", len(acts), "has", clip, clip in acts)

# 动画文件里的骨骼摆件不参与渲染
anim_objs = [o for o in bpy.data.objects if o.type in {"ARMATURE", "MESH"} and o is not arm and o not in meshes]
for o in anim_objs:
    o.hide_render = True

act = acts[clip]
if arm.animation_data is None:
    arm.animation_data_create()
arm.animation_data.action = act
slots = list(act.slots) if hasattr(act, "slots") else []
if slots:
    try:
        arm.animation_data.action_slot = slots[0]
    except Exception as e:
        print("SLOT_ERR", e)
bpy.context.scene.frame_set(frame)
bpy.context.view_layer.update()

# 骨骼是否真的动了
pb = arm.pose.bones.get("Hips")
if pb:
    print("HIPS_LOC", tuple(round(v, 4) for v in pb.location))
pb2 = arm.pose.bones.get("LeftUpLeg")
if pb2:
    print("LEFTUPLEG_ROT", tuple(round(v, 4) for v in pb2.rotation_quaternion))
for m in meshes:
    dg = bpy.context.evaluated_depsgraph_get()
    ev = m.evaluated_get(dg)
    co = [ev.matrix_world @ v.co for v in ev.to_mesh().vertices]
    if co:
        print("DEFORM", m.name, "z", round(min(c.z for c in co), 3), round(max(c.z for c in co), 3))

# 渲染
sc = bpy.context.scene
try:
    sc.render.engine = "BLENDER_EEVEE_NEXT"
except Exception:
    sc.render.engine = "BLENDER_EEVEE"
sc.render.resolution_x, sc.render.resolution_y = 620, 760
sc.view_settings.view_transform = "Standard"

light = bpy.data.lights.new("Key", type="SUN")
light.energy = 4.0
lo = bpy.data.objects.new("Key", light)
bpy.context.collection.objects.link(lo)
lo.rotation_euler = (math.radians(55), 0, math.radians(-40))

world = bpy.data.worlds.new("W")
sc.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.86, 0.87, 0.89, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 1.1

cd = bpy.data.cameras.new("Cam")
cd.type = "ORTHO"
cd.ortho_scale = 2.4
cam = bpy.data.objects.new("Cam", cd)
bpy.context.collection.objects.link(cam)
sc.camera = cam
view = argv[4] if len(argv) > 4 else "front"
if view == "side":
    cam.location = (-6, 0, 0.95)
    cam.rotation_euler = (math.radians(90), 0, math.radians(-90))
else:
    cam.location = (0, -6, 0.95)
    cam.rotation_euler = (math.radians(90), 0, 0)
sc.render.filepath = out
bpy.ops.render.render(write_still=True)
print("RENDERED", out)
