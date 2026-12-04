"""组装 ithappy 卡通学生的一对情侣，导出两个可直接进 Unity 的 FBX。

用法：
    blender -b -P build_couple.py -- [输出目录]

左侧女生：长发（自建 Hairstyle_Long_001）+ 微笑脸 + 蓝V领T + 灰短裤 + 黑袜 + 白鞋
右侧男生：侧分短发 + 墨镜 + 同款衣服（情侣装），靠发型和墨镜与女生区分

两人共用 ithappy 的 Humanoid 骨架（Body_010），导出时保留骨骼，
Unity 里导入后挂 Character_Movement.controller 即可复用现有动画。
"""

import bpy
import math
import sys
from mathutils import Matrix

ROOT = "E:/1FairyOnTheTree/CampusRunSimulator/Project/Client/Assets"
PACK = ROOT + "/ithappy/Creative_Characters_FREE"
MESH = PACK + "/Meshes"
LONG_HAIR = ROOT + "/GameRes/Models/Hairstyle_Long_001.fbx"
TEX = PACK + "/Textures/Textures.png"

OUT_DIR = ROOT + "/GameRes/Models"
if "--" in sys.argv:
    rest = sys.argv[sys.argv.index("--") + 1:]
    if rest:
        OUT_DIR = rest[0]

FEMALE_PARTS = [
    "Body/Body_010.fbx",
    "Faces/Male_emotion_happy_002.fbx",
    "Outwear/Outwear_004.fbx",
    "Shorts/Shorts_003.fbx",
    "Shoes/Shoe_Sneakers_009.fbx",
]
MALE_PARTS = [
    "Body/Body_010.fbx",
    "Faces/Male_emotion_usual_001.fbx",
    "Hairstyle/Hairstyle_Male_001.fbx",
    "Glasses/Glasses_006.fbx",
    "Outwear/Outwear_004.fbx",
    "Pants/Pants_009.fbx",
    "Shoes/Shoe_Sneakers_009.fbx",
]


def make_material():
    mat = bpy.data.materials.new("CampusColor")
    mat.use_nodes = True
    nt = mat.node_tree
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(TEX)
    nt.links.new(tex.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
    nt.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.85
    return mat


def build(tag, parts, mat, long_hair=False):
    """导入部件并统一到同一套骨架上。"""
    arm, meshes = None, []
    for rel in parts:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=MESH + "/" + rel, use_anim=False)
        new = [o for o in bpy.data.objects if o not in before]
        arms = [o for o in new if o.type == "ARMATURE"]
        ms = [o for o in new if o.type == "MESH"]
        if arm is None and arms:
            arm = arms[0]
            arm.name = tag + "_Arm"
        for m in ms:
            mw = m.matrix_world.copy()
            m.parent = arm
            m.matrix_world = mw
            for mod in m.modifiers:
                if mod.type == "ARMATURE":
                    mod.object = arm
            m.data.materials.clear()
            m.data.materials.append(mat)
            m.name = tag + "_" + m.name.split(".")[0]
            meshes.append(m)
        for a in arms:
            if a is not arm:
                bpy.data.objects.remove(a, do_unlink=True)

    if long_hair:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=LONG_HAIR, use_anim=False)
        h = [o for o in bpy.data.objects if o not in before and o.type == "MESH"][0]
        # 顶点已在 Head 骨骼局部空间，挂到骨骼上矩阵归零即贴合
        h.parent = arm
        h.parent_type = "BONE"
        h.parent_bone = "Head"
        h.matrix_world = arm.matrix_world @ arm.data.bones["Head"].matrix_local
        h.data.materials.clear()
        h.data.materials.append(mat)
        h.name = tag + "_Hair"
        meshes.append(h)
    return arm, meshes


def export(arm, meshes, path):
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True,
        bake_anim=False,
        add_leaf_bones=False,
        mesh_smooth_type="FACE",
        path_mode="AUTO",
        primary_bone_axis="Y",
        secondary_bone_axis="X",
    )
    print("EXPORTED", path)


def setup_render(w, h, ortho, cx, cz):
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = w
    sc.render.resolution_y = h
    sc.view_settings.view_transform = "Standard"

    light = bpy.data.lights.new("Key", type="SUN")
    light.energy = 4.0
    lo = bpy.data.objects.new("Key", light)
    bpy.context.collection.objects.link(lo)
    lo.rotation_euler = (math.radians(55), 0, math.radians(-40))

    world = bpy.data.worlds.new("W")
    sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.86, 0.87, 0.89, 1)
    bg.inputs[1].default_value = 1.1

    cam_data = bpy.data.cameras.new("Cam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho
    cam = bpy.data.objects.new("Cam", cam_data)
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    return cam, cx, cz


def render(cam, cx, cz, view, path):
    if view == "back":
        cam.location = (cx, 6, cz)
        cam.rotation_euler = (math.radians(90), 0, math.radians(180))
    else:
        cam.location = (cx, -6, cz)
        cam.rotation_euler = (math.radians(90), 0, 0)
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("RENDERED", path)


def relax_arms(arm):
    """渲染前把 T-pose 的手臂放下来，仅为看清版型，不影响导出的资产。"""
    for name, ang in (("LeftArm", 72), ("RightArm", -72)):
        pb = arm.pose.bones.get(name)
        if pb:
            pb.matrix = Matrix.Rotation(math.radians(ang), 4, "Y") @ pb.matrix
    bpy.context.view_layer.update()


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    mat = make_material()

    arm_f, mesh_f = build("Female", FEMALE_PARTS, mat, long_hair=True)
    arm_m, mesh_m = build("Male", MALE_PARTS, mat)

    for tag, arm in (("Female", arm_f), ("Male", arm_m)):
        print("ARM", tag, "scale", tuple(round(v, 3) for v in arm.matrix_world.to_scale()),
              "loc", tuple(round(v, 3) for v in arm.matrix_world.translation))

    export(arm_f, mesh_f, OUT_DIR + "/CoupleFemale.fbx")
    export(arm_m, mesh_m, OUT_DIR + "/CoupleMale.fbx")

    # 排开做对比渲染
    off = Matrix.Translation((0.72, 0, 0))
    arm_m.matrix_world = off @ arm_m.matrix_world
    bpy.context.view_layer.update()
    relax_arms(arm_f)
    relax_arms(arm_m)

    cam, cx, cz = setup_render(900, 1100, 2.02, 0.36, 0.92)
    tmp = "C:/Users/ASUS/AppData/Local/Temp/hair"
    render(cam, cx, cz, "front", tmp + "/couple_front.png")
    render(cam, cx, cz, "back", tmp + "/couple_back.png")

    for m in mesh_f + mesh_m:
        print("PART", m.name, len(m.data.polygons), "tris")


main()
