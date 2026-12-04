"""组装四个角色外观，用于出预览图，并归档一份 FBX 到 Project/ArtSource/NPC。

用法：
    blender -b -P build_characters.py

注意：进 Unity 的正式资产不是这些 FBX，而是 Assets/Editor/CampusNpcSetup.cs
用 Base_Mesh 换槽位装配出来的预制体 —— 那样材质直接用项目自带的 Color.mat
（URP Lit），骨架和 Avatar 与玩家完全一致。FBX 走 Unity 的默认材质导入，
在 URP 工程里会变成粉色，只适合拿来看外形。

产出（Project/ArtSource/NPC/）：
    RunningStudent.fbx  跑步同学  橙连帽衫 + 绿工装裤 + 白球鞋 + 蓬松短发
    CoupleFemale.fbx    情侣女生  长发（自建 Hairstyle_Long_001）+ 微笑脸 + 蓝V领T + 灰短裤 + 白鞋
    CoupleMale.fbx      情侣男生  侧分短发 + 墨镜 + 同款蓝V领T + 浅蓝长裤 + 白鞋
    SecurityGuard.fbx   保安      深藏青制服 + 同色长裤 + 深色鞋 + 护目镜头盔

渲染核对图输出到 Temp/npc/：lineup_front.png / lineup_back.png。
套动画的验证用 verify_pose.py。
"""

import bpy
import math
import os
import sys
from mathutils import Matrix

ROOT = "E:/1FairyOnTheTree/CampusRunSimulator/Project/Client/Assets"
PACK = ROOT + "/ithappy/Creative_Characters_FREE"
MESH = PACK + "/Meshes"
TEX = PACK + "/Textures/Textures.png"
LONG_HAIR = ROOT + "/GameRes/Models/Hairstyle_Long_001.fbx"
ANIM_FBX = PACK + "/Animations/Animation_Mesh/Aminset_Basic.fbx"
OUT_DIR = "E:/1FairyOnTheTree/CampusRunSimulator/Project/ArtSource/NPC"
TMP = "C:/Users/ASUS/AppData/Local/Temp/npc"

SKIN = "skin"      # 调色板材质：皮肤、脸、头发
CLOTH = "cloth"    # 调色板材质：衣服
NAVY = "navy"      # 保安上衣深藏青
PANTS_MAT = "pants"  # 保安长裤，比上衣再深一档
BOOT = "boot"      # 保安鞋近黑

PLAYER = ("Player", [
    ("Body/Body_010.fbx", SKIN),
    ("Faces/Male_emotion_usual_001.fbx", SKIN),
    ("Hairstyle/Hairstyle_Male_005.fbx", SKIN),
    ("Glasses/Glasses_004.fbx", CLOTH),
    ("Outwear/Outwear_043.fbx", CLOTH),
    ("Pants/Pants_009.fbx", CLOTH),
    ("Shoes/Shoe_Sneakers_009.fbx", CLOTH),
])

RUNNER = ("RunningStudent", [
    ("Body/Body_010.fbx", SKIN),
    ("Faces/Male_emotion_happy_002.fbx", SKIN),
    ("Hairstyle Single/Hairstyle_Male_Single_006.fbx", SKIN),
    ("Outwear/Outwear_050.fbx", CLOTH),
    ("Pants/Pants_010.fbx", CLOTH),
    ("Shoes/Shoe_Sneakers_009.fbx", CLOTH),
])

COUPLE_F = ("CoupleFemale", [
    ("Body/Body_010.fbx", SKIN),
    ("Faces/Male_emotion_happy_002.fbx", SKIN),
    ("Outwear/Outwear_004.fbx", CLOTH),
    ("Shorts/Shorts_003.fbx", CLOTH),
    ("Shoes/Shoe_Sneakers_009.fbx", CLOTH),
])

COUPLE_M = ("CoupleMale", [
    ("Body/Body_010.fbx", SKIN),
    ("Faces/Male_emotion_usual_001.fbx", SKIN),
    ("Hairstyle/Hairstyle_Male_001.fbx", SKIN),
    ("Glasses/Glasses_006.fbx", CLOTH),
    ("Outwear/Outwear_004.fbx", CLOTH),
    ("Pants/Pants_009.fbx", CLOTH),
    ("Shoes/Shoe_Sneakers_009.fbx", CLOTH),
])

GUARD = ("SecurityGuard", [
    ("Body/Body_010.fbx", SKIN),
    ("Faces/Male_emotion_angry_003.fbx", SKIN),
    ("Hat Single/Hat_Single_013.fbx", SKIN),
    ("Outwear/Outwear_043.fbx", NAVY),
    ("Pants/Pants_009.fbx", PANTS_MAT),
    ("Shoes/Shoe_Sneakers_009.fbx", BOOT),
])


def make_material(name, color=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    if color is None:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(TEX)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, use_anim=False)
    return [o for o in bpy.data.objects if o not in before]


def build(tag, parts, mats):
    arm, meshes = None, []
    for rel, mat_key in parts:
        new = import_fbx(MESH + "/" + rel)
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
            m.data.materials.append(mats[mat_key])
            m.name = tag + "_" + m.name.split(".")[0]
            meshes.append(m)
        for a in arms:
            if a is not arm:
                bpy.data.objects.remove(a, do_unlink=True)

    # 自建长发：顶点已在 Head 骨骼局部空间，挂到骨骼归零即贴合
    if tag == "CoupleFemale":
        new = import_fbx(LONG_HAIR)
        h = [o for o in new if o.type == "MESH"][0]
        h.parent = arm
        h.parent_type = "BONE"
        h.parent_bone = "Head"
        h.matrix_world = arm.matrix_world @ arm.data.bones["Head"].matrix_local
        h.data.materials.clear()
        h.data.materials.append(mats[SKIN])
        h.name = tag + "_HairLong"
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


def relax_arms(arm):
    """渲染前把 T-pose 手臂放下，只影响视口，不影响导出。"""
    for name, ang in (("LeftArm", 72), ("RightArm", -72)):
        pb = arm.pose.bones.get(name)
        if pb:
            pb.matrix = Matrix.Rotation(math.radians(ang), 4, "Y") @ pb.matrix
    bpy.context.view_layer.update()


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

    cd = bpy.data.cameras.new("Cam")
    cd.type = "ORTHO"
    cd.ortho_scale = ortho
    cam = bpy.data.objects.new("Cam", cd)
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


def load_actions():
    """从动画包取出片段，供渲染时套到角色骨架上验证。"""
    bpy.ops.import_scene.fbx(filepath=ANIM_FBX, use_anim=True)
    acts = {a.name.split("|")[-1]: a for a in bpy.data.actions}
    for o in list(bpy.data.objects):
        if o.type in {"ARMATURE", "MESH"}:
            bpy.data.objects.remove(o, do_unlink=True)
    return acts


def apply_action(arm, act, frame):
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = act
    try:
        slots = list(act.slots)
        if slots:
            arm.animation_data.action_slot = slots[0]
    except AttributeError:
        pass
    bpy.context.scene.frame_set(frame)
    bpy.context.view_layer.update()


def main():
    if not os.path.isdir(TMP):
        os.makedirs(TMP)
    bpy.ops.wm.read_factory_settings(use_empty=True)

    mats = {
        SKIN: make_material("CampusColor"),
        CLOTH: make_material("CampusColor"),
        NAVY: make_material("GuardNavy", (0.090, 0.125, 0.215, 1)),
        PANTS_MAT: make_material("GuardPants", (0.045, 0.060, 0.110, 1)),
        BOOT: make_material("GuardBoot", (0.030, 0.032, 0.038, 1)),
    }
    # 皮肤与衣服共用一个调色板材质，便于 Unity 合批
    mats[CLOTH] = mats[SKIN]

    built = {}
    for tag, parts in (PLAYER, RUNNER, COUPLE_F, COUPLE_M, GUARD):
        arm, meshes = build(tag, parts, mats)
        built[tag] = (arm, meshes)
        print("BUILT", tag, "parts", len(meshes), "bones", len(arm.data.bones),
              "tris", sum(len(m.data.polygons) for m in meshes))

    for tag in ("RunningStudent", "CoupleFemale", "CoupleMale", "SecurityGuard"):
        arm, meshes = built[tag]
        export(arm, meshes, OUT_DIR + "/" + tag + ".fbx")

    # ---- 五人对比图 ----
    order = ["Player", "RunningStudent", "CoupleFemale", "CoupleMale", "SecurityGuard"]
    gap = 0.78
    for i, tag in enumerate(order):
        arm = built[tag][0]
        if i:
            arm.matrix_world = Matrix.Translation((i * gap, 0, 0)) @ arm.matrix_world
        relax_arms(arm)
    bpy.context.view_layer.update()

    cam, cx, cz = setup_render(1500, 760, 4.9, (len(order) - 1) * gap / 2, 0.95)
    render(cam, cx, cz, "front", TMP + "/lineup_front.png")
    render(cam, cx, cz, "back", TMP + "/lineup_back.png")

    # 动画验证见 verify_pose.py（同一骨架套 Run_Forward / Walk_Forward 渲染侧视图）


main()
