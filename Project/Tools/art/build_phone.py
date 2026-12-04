# pyright: reportMissingImports=false, reportAttributeAccessIssue=false, reportOptionalMemberAccess=false
"""从 CC0 手机模型裁出校园场景用的手机道具。

只在命令行跑：blender -b -P。不要通过 Blender MCP 的 execute_blender_code 调用，
脚本开头的 read_factory_settings 会重置偏好、卸载插件，MCP 连接会随之断开。

用法：
    blender -b -P build_phone.py

源模型：grab3d.com 的 Smartphone，CC0，文件名 smartphone.fbx，
已归档到 Project/ArtSource/Props/_source/。原模型带 2048 的 PBR 贴图和粉壳，
这里只留几何：减面到千面以内，材质换成项目调色板的深石板色，
屏幕单独一个近黑材质，便于后续贴应用画面。

坐标：源模型 Y 轴为长边、Z 轴为屏幕法线。这里保持原样，
FBX 导出时由 Blender 统一做 Z 轴向上转换，Unity 里长边竖直、屏幕朝 +Z。

产出：
    Project/ArtSource/Props/CampusPhone.fbx
    Project/ArtSource/Props/CampusPhone.blend
    Project/ArtSource/Props/preview/  预览图
"""


import math
import os

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(os.path.dirname(HERE))
SRC = PROJECT + "/ArtSource/Props/_source/smartphone.fbx"
OUT_DIR = PROJECT + "/ArtSource/Props"
PREVIEW = OUT_DIR + "/preview"

BODY_COLOR = (0.150, 0.180, 0.205, 1)   # 深石板，跑道红与草地绿之间的中性色
SCREEN_COLOR = (0.030, 0.045, 0.055, 1)  # 熄屏近黑，带一点冷调
TRIS_BODY = 648
TRIS_GLASS = 252


def flat_material(name, color, rough, metal=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = rough
    bsdf.inputs["Metallic"].default_value = metal
    return mat


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def ensure_dir(path):
    try:
        os.makedirs(path, exist_ok=True)
    except OSError as exc:
        raise RuntimeError("无法创建目录 " + path + ": " + str(exc)) from exc



def tri_count(obj):
    return sum(max(0, len(p.vertices) - 2) for p in obj.data.polygons)


def collect_parts():
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=SRC)
    new = [o for o in bpy.data.objects if o not in before]
    body = next(o for o in new if o.name.startswith("smartphone_body"))
    glass = next(o for o in new if o.name.startswith("smartphone_glass"))
    for o in new:
        if o not in (body, glass):
            bpy.data.objects.remove(o, do_unlink=True)
    # 解开空物体的父子关系，保留世界变换
    for o in (body, glass):
        mw = o.matrix_world.copy()
        o.parent = None
        o.matrix_world = mw
    return body, glass


def decimate(obj, target):
    current = tri_count(obj)
    if current <= target:
        return
    mod = obj.modifiers.new("dec", "DECIMATE")
    mod.ratio = max(0.05, target / current)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def assign_single(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def main():
    ensure_dir(PREVIEW)
    ensure_dir(OUT_DIR)
    clear_scene()

    body_mat = flat_material("PhoneBody", BODY_COLOR, 0.42, 0.15)
    screen_mat = flat_material("PhoneScreen", SCREEN_COLOR, 0.12, 0.0)

    body, glass = collect_parts()
    decimate(body, TRIS_BODY)
    decimate(glass, TRIS_GLASS)
    assign_single(body, body_mat)
    assign_single(glass, screen_mat)

    bpy.ops.object.select_all(action="DESELECT")
    body.select_set(True)
    glass.select_set(True)
    bpy.context.view_layer.objects.active = body
    bpy.ops.object.join()
    phone = bpy.context.view_layer.objects.active
    phone.name = "CampusPhone"
    phone.data.name = "CampusPhoneMesh"

    # 原点落在机身中心，缩放归零，方便挂到手上
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")

    dims = tuple(round(v, 4) for v in phone.dimensions)
    tris = tri_count(phone)
    print("PHONE dims", dims, "tris", tris, "slots", [s.material.name for s in phone.material_slots])

    bpy.ops.object.select_all(action="DESELECT")
    phone.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=OUT_DIR + "/CampusPhone.fbx",
        use_selection=True,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        bake_anim=False,
        add_leaf_bones=False,
        mesh_smooth_type="FACE",
        path_mode="AUTO",
        axis_forward="-Z",
        axis_up="Y",
    )
    print("EXPORTED", OUT_DIR + "/CampusPhone.fbx")
    bpy.ops.wm.save_as_mainfile(filepath=OUT_DIR + "/CampusPhone.blend")

    setup_render(phone)
    shoot("phone_front.png", (0.35, -1.0, 0.55))
    shoot("phone_screen.png", (0.02, -0.02, 1.0))
    shoot("phone_side.png", (1.0, -0.15, 0.12))


def setup_render(target):
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = 720
    sc.render.resolution_y = 720
    sc.view_settings.view_transform = "Standard"

    light = bpy.data.lights.new("Key", type="SUN")
    light.energy = 3.5
    lo = bpy.data.objects.new("Key", light)
    sc.collection.objects.link(lo)
    lo.rotation_euler = (math.radians(58), 0, math.radians(-35))

    world = bpy.data.worlds.new("W")
    sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.80, 0.82, 0.84, 1)
    bg.inputs[1].default_value = 1.0

    cd = bpy.data.cameras.new("Cam")
    cd.lens = 70
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def shoot(name, direction):
    sc = bpy.context.scene
    phone = bpy.data.objects["CampusPhone"]
    ctr = phone.matrix_world.translation
    d = Vector(direction).normalized()
    sc.camera.location = ctr + d * 0.42
    look = ctr - sc.camera.location
    sc.camera.rotation_euler = look.to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = PREVIEW + "/" + name
    bpy.ops.render.render(write_still=True)
    print("RENDERED", sc.render.filepath)


main()
