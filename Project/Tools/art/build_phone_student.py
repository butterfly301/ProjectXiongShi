# pyright: reportMissingImports=false, reportAttributeAccessIssue=false, reportOptionalMemberAccess=false
"""组装"举着手机的同学"，把 CC0 手机挂进左手向跑道伸出，出一段挥手循环。

只在命令行跑：blender -b -P。不要通过 Blender MCP 的 execute_blender_code 调用，
脚本开头的 read_factory_settings 会重置偏好、卸载插件，MCP 连接会随之断开。

用法：
    blender -b -P build_phone_student.py            出默认造型 PhoneStudent.fbx
    blender -b -P build_phone_student.py -- b       出变体 B
    blender -b -P build_phone_student.py -- c       出变体 C

和 build_characters.py 同一套路：部件来自 ithappy 免费包，共享项目调色板材质。
差别有三处：
  1. 发型取包里其他角色没用过的那一套；
  2. 左臂向侧前方伸出把手机举在身前，手指包住机身，手机蒙皮到 LeftHand 骨骼，
     Unity 里跟着手臂一起动，不需要额外挂点；
  3. 出一段 48 帧循环，动作只有整条手臂绕肩上下摆动，手机随之起落。

产出：
    Project/ArtSource/NPC/PhoneStudent.fbx   含网格、骨架、Idle_PhoneHold 动画
    Project/ArtSource/NPC/PhoneStudent.blend
    Project/ArtSource/NPC/preview/  正面与四分之三视角预览图
"""


import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(os.path.dirname(HERE))
ASSETS = PROJECT + "/Client/Assets"
PACK = ASSETS + "/ithappy/Creative_Characters_FREE"
MESH = PACK + "/Meshes"
TEX = PACK + "/Textures/Textures.png"
PHONE_FBX = PROJECT + "/ArtSource/Props/CampusPhone.fbx"
OUT_DIR = PROJECT + "/ArtSource/NPC"
PREVIEW = OUT_DIR + "/preview"

TAG = "PhoneStudent"
PREVIEW_NAME = "student"
PARTS = [
    ("Body/Body_010.fbx", "skin"),
    ("Faces/Male_emotion_happy_002.fbx", "skin"),
    ("Hairstyle/Hairstyle_Male_005.fbx", "skin"),
    ("Outwear/Outwear_004.fbx", "cloth"),
    ("Shorts/Shorts_003.fbx", "cloth"),
    ("Shoes/Shoe_Slippers_002.fbx", "cloth"),
]

# 部件条目第三项是目标色相位置：调色板贴图横向是一条色相环，把部件 UV 的 u
# 整体平移到目标位置就换色，明暗由 v（贴图纵向分带）保留。只对 u 范围窄的
# 单色部件用，多彩部件（马甲、草帽）平移会串色。
VARIANTS = {
    "b": {
        "tag": "PhoneStudent_B",
        "preview": "student_b",
        "parts": [
            ("Body/Body_010.fbx", "skin"),
            ("Faces/Male_emotion_happy_002.fbx", "skin"),
            ("Hairstyle/Hairstyle_Male_001.fbx", "skin"),
            ("Outwear/Outwear_050.fbx", "cloth", 0.65),
            ("Pants/Pants_009.fbx", "cloth", 0.21),
            ("Shoes/Shoe_Sneakers_009.fbx", "cloth"),
        ],
    },
    "c": {
        "tag": "PhoneStudent_C",
        "preview": "student_c",
        "parts": [
            ("Body/Body_010.fbx", "skin"),
            ("Faces/Male_emotion_usual_001.fbx", "skin"),
            ("Hairstyle Single/Hairstyle_Male_Single_006.fbx", "skin"),
            ("Outfit/Outfit_010.fbx", "cloth", 0.20),
            ("Shoes/Shoe_Slippers_002.fbx", "cloth"),
        ],
    },
}

SIDE = "Left"
PROP_BONE = SIDE + "Hand"
FPS = 24
LOOP_END = 49

BASE_ELEV_DEG = 12.0
SWING_DEG = 22.0
TILT_FORWARD_DEG = 10.0
FOREARM_EXTRA_DEG = 7.0
PALM_SIGN = 1.0
RIGHT_UPPER_DIR = (-0.12, -0.94, 0.20)
RIGHT_FORE_DIR = (-0.08, -0.93, 0.36)
RIGHT_HAND_DIR = (-0.06, -0.92, 0.38)


def ensure_dir(path):
    try:
        os.makedirs(path, exist_ok=True)
    except OSError as exc:
        raise RuntimeError("无法创建目录 " + path + ": " + str(exc)) from exc


def make_material(name, color=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    if color is None:
        tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(TEX)
        mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.85
    return mat


def select_variant():
    """命令行 `-- b` 切到变体，不改动默认造型的产物路径。"""
    argv = sys.argv
    if "--" not in argv:
        return
    rest = argv[argv.index("--") + 1:]
    if not rest:
        return
    key = rest[0].lower()
    if key not in VARIANTS:
        raise SystemExit("未知变体 " + key + "，可选: " + ", ".join(sorted(VARIANTS)))
    cfg = VARIANTS[key]
    global TAG, PARTS, PREVIEW_NAME
    TAG = cfg["tag"]
    PARTS = cfg["parts"]
    PREVIEW_NAME = cfg["preview"]


def shift_hue(obj, target):
    """把部件的色相整片移到 target（u 坐标），明暗分带保持不变。"""
    layer = obj.data.uv_layers.active
    if layer is None:
        raise RuntimeError(obj.name + " 没有 UV，无法换色")
    us = [d.uv.x for d in layer.data]
    mid = (min(us) + max(us)) * 0.5
    du = target - mid
    for d in layer.data:
        d.uv.x = (d.uv.x + du) % 1.0
    print("HUE", obj.name, "mid", round(mid, 3), "target", target, "du", round(du, 3))


def import_fbx(path, anim=False):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, use_anim=anim)
    return [o for o in bpy.data.objects if o not in before]


def build_body(mats):
    arm = None
    meshes = []
    for part in PARTS:
        rel, key = part[0], part[1]
        hue = part[2] if len(part) > 2 else None
        new = import_fbx(MESH + "/" + rel)
        arms = [o for o in new if o.type == "ARMATURE"]
        if arm is None and arms:
            arm = arms[0]
            arm.name = TAG + "_Arm"
        for m in [o for o in new if o.type == "MESH"]:
            bake_into_armature(m, arm)
            for mod in m.modifiers:
                if mod.type == "ARMATURE":
                    mod.object = arm
            m.data.materials.clear()
            m.data.materials.append(mats[key])
            m.name = TAG + "_" + m.name.split(".")[0]
            if hue is not None:
                shift_hue(m, hue)
            meshes.append(m)
        for a in arms:
            if a is not arm:
                bpy.data.objects.remove(a, do_unlink=True)
    return arm, meshes


def bake_into_armature(obj, arm):
    """把物体变换烘进顶点，顶点坐标与骨架同空间，绑定矩阵才与 Unity 一致。"""
    to_armature = arm.matrix_world.inverted() @ obj.matrix_world
    obj.data.transform(to_armature)
    obj.parent = arm
    obj.matrix_parent_inverse = Matrix.Identity(4)
    obj.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


def rest_frame(arm):
    """T-pose 下持手机那只手的掌心坐标系，用来把手机摆进手里。"""
    b = arm.data.bones
    wrist = b[SIDE + "Hand"].head_local
    knuckle = b[SIDE + "HandMiddle1"].head_local
    index_k = b[SIDE + "HandIndex1"].head_local
    pinky_k = b[SIDE + "HandPinky1"].head_local
    hand_dir = (knuckle - wrist).normalized()
    across = (index_k - pinky_k).normalized()
    palm = hand_dir.cross(across).normalized()
    global PALM_SIGN
    PALM_SIGN = 1.0
    if palm.dot(Vector((0, -1, 0))) < 0:
        palm = -palm
        PALM_SIGN = -1.0
    center = (wrist + knuckle) / 2 + hand_dir * 0.022 + palm * 0.011
    return hand_dir, palm, center


def attach_phone(arm, hand_dir, palm, center):
    # 蒙皮到 RightHand，避开只作挂点的附件骨
    phone = [o for o in import_fbx(PHONE_FBX) if o.type == "MESH"][0]
    phone.name = TAG + "_Phone"
    long_axis = long_local_axis(phone)
    screen_axis = screen_local_axis(phone)
    print("PHONE_AXES long", tuple(long_axis), "screen", tuple(round(v, 2) for v in screen_axis))
    if abs(long_axis.dot(screen_axis)) > 0.9:
        raise ValueError("手机长轴与屏幕法线重合，无法建立朝向")
    local_third = long_axis.cross(screen_axis).normalized()
    screen_axis = local_third.cross(long_axis).normalized()
    target_third = hand_dir.cross(palm).normalized()
    local_basis = Matrix((
        (long_axis.x, screen_axis.x, local_third.x),
        (long_axis.y, screen_axis.y, local_third.y),
        (long_axis.z, screen_axis.z, local_third.z),
    ))
    target_basis = Matrix((
        (hand_dir.x, palm.x, target_third.x),
        (hand_dir.y, palm.y, target_third.y),
        (hand_dir.z, palm.z, target_third.z),
    ))
    basis = (target_basis @ local_basis.transposed()).to_4x4()
    phone.matrix_world = arm.matrix_world @ Matrix.Translation(center) @ basis
    bake_into_armature(phone, arm)
    vg = phone.vertex_groups.new(name=PROP_BONE)
    vg.add(range(len(phone.data.vertices)), 1.0, "REPLACE")
    mod = phone.modifiers.new("arm", "ARMATURE")
    mod.object = arm
    return phone


def screen_local_axis(phone):
    """手机局部坐标里的屏幕法线，按屏幕面面积加权。"""
    idx = [i for i, m in enumerate(phone.data.materials) if m is not None and "Screen" in m.name]
    acc = Vector((0.0, 0.0, 0.0))
    for poly in phone.data.polygons:
        if poly.material_index in idx:
            acc += poly.normal * poly.area
    if acc.length < 1e-9:
        return Vector((0.0, 0.0, 1.0))
    return acc.normalized()


def long_local_axis(phone):
    """手机局部坐标里的长轴，取包围盒最大的那一维。"""
    co = [v.co for v in phone.data.vertices]
    lo = Vector((min(c.x for c in co), min(c.y for c in co), min(c.z for c in co)))
    hi = Vector((max(c.x for c in co), max(c.y for c in co), max(c.z for c in co)))
    size = hi - lo
    idx = max(range(3), key=lambda i: size[i])
    axis = Vector((0.0, 0.0, 0.0))
    axis[idx] = 1.0
    return axis


def screen_normal_world(phone):
    """按屏幕面积最大的面法线算屏幕朝向，用形变后的顶点位置。"""
    idx = [i for i, m in enumerate(phone.data.materials) if m is not None and "Screen" in m.name]
    dg = bpy.context.evaluated_depsgraph_get()
    ev = phone.evaluated_get(dg)
    me = ev.to_mesh()
    acc = Vector((0.0, 0.0, 0.0))
    for poly in me.polygons:
        if poly.material_index not in idx:
            continue
        pts = [ev.matrix_world @ me.vertices[i].co for i in poly.vertices[:3]]
        acc += (pts[1] - pts[0]).cross(pts[2] - pts[0]) * 0.5
    ev.to_mesh_clear()
    if acc.length < 1e-9:
        return Vector((0.0, 0.0, 1.0))
    return acc.normalized()


def aim(arm, name, direction):
    pb = arm.pose.bones[name]
    bpy.context.view_layer.update()
    cur = (pb.tail - pb.head).normalized()
    q = cur.rotation_difference(Vector(direction).normalized())
    pivot = pb.head.copy()
    rot = q.to_matrix().to_4x4()
    pb.matrix = Matrix.Translation(pivot) @ rot @ Matrix.Translation(-pivot) @ pb.matrix
    bpy.context.view_layer.update()


def reset_pose(arm):
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


def curl_fingers(arm):
    """手指朝手腕方向收，把机身包住。"""
    wrist = arm.pose.bones[SIDE + "Hand"].head
    for part in ("Index", "Middle", "Ring", "Pinky"):
        for seg in ("1", "2"):
            bone = SIDE + "Hand" + part + seg
            pb = arm.pose.bones[bone]
            aim(arm, bone, wrist + (pb.head - wrist) * 0.35 - pb.head)
    for seg in ("1", "2"):
        bone = SIDE + "HandThumb" + seg
        pb = arm.pose.bones[bone]
        aim(arm, bone, wrist + (pb.head - wrist) * 0.45 - pb.head)


def signed_angle(axis, a, b):
    """a、b 已投影到垂直于 axis 的平面上，返回绕 axis 从 a 转到 b 的有符号角。"""
    return math.atan2(axis.dot(a.cross(b)), a.dot(b))


def twist_hand(arm, toward):
    """绕手掌自身轴转动，把手心转向 toward。手机屏幕与手心同向，屏幕朝向由它决定。"""
    pb = arm.pose.bones[SIDE + "Hand"]
    axis = (pb.tail - pb.head).normalized()
    palm = pose_palm_normal(arm)
    palm = (palm - axis * palm.dot(axis)).normalized()
    target = toward - axis * toward.dot(axis)
    if target.length < 1e-4:
        return
    delta = signed_angle(axis, palm, target.normalized())
    pivot = pb.head.copy()
    rot = Matrix.Rotation(delta, 4, axis)
    pb.matrix = Matrix.Translation(pivot) @ rot @ Matrix.Translation(-pivot) @ pb.matrix
    bpy.context.view_layer.update()


def turn_head(arm, degrees):
    """头绕竖直轴转向伸展的那只手，正值朝左。"""
    pb = arm.pose.bones["Head"]
    pivot = pb.head.copy()
    rot = Matrix.Rotation(math.radians(degrees), 4, Vector((0.0, 1.0, 0.0)))
    pb.matrix = Matrix.Translation(pivot) @ rot @ Matrix.Translation(-pivot) @ pb.matrix
    bpy.context.view_layer.update()


def pose(arm, swing=0.0):
    """swing 是整条手臂绕肩上下摆动的角度，单位度，正值向上。"""
    reset_pose(arm)
    elev = math.radians(BASE_ELEV_DEG + swing)
    lean = math.sin(math.radians(TILT_FORWARD_DEG))
    upper = Vector((math.cos(elev), math.sin(elev), lean)).normalized()
    fore_elev = elev + math.radians(FOREARM_EXTRA_DEG)
    fore = Vector((math.cos(fore_elev), math.sin(fore_elev), lean * 1.6)).normalized()
    hand = Vector((math.cos(fore_elev), math.sin(fore_elev), lean * 1.2)).normalized()
    aim(arm, SIDE + "Arm", upper)
    aim(arm, SIDE + "ForeArm", fore)
    aim(arm, SIDE + "Hand", hand)
    aim(arm, "RightArm", RIGHT_UPPER_DIR)
    aim(arm, "RightForeArm", RIGHT_FORE_DIR)
    aim(arm, "RightHand", RIGHT_HAND_DIR)
    aim(arm, "Spine1", (0.03, 1.0, 0.05))
    aim(arm, "Head", (0.0, 1.0, 0.10))
    turn_head(arm, 26.0)
    curl_fingers(arm)
    twist_hand(arm, Vector((0.0, 0.0, 1.0)))


def elbow_angle(arm):
    u = (arm.pose.bones[SIDE + "Arm"].tail - arm.pose.bones[SIDE + "Arm"].head).normalized()
    f = (arm.pose.bones[SIDE + "ForeArm"].tail - arm.pose.bones[SIDE + "ForeArm"].head).normalized()
    return round(math.degrees(u.angle(f)), 1)


def pose_palm_normal(arm):
    wrist = arm.pose.bones[SIDE + "Hand"].head
    knuckle = arm.pose.bones[SIDE + "HandMiddle1"].head
    across = (arm.pose.bones[SIDE + "HandIndex1"].head - arm.pose.bones[SIDE + "HandPinky1"].head).normalized()
    hand_dir = (knuckle - wrist).normalized()
    return hand_dir.cross(across).normalized() * PALM_SIGN


def keyframe(arm, frames):
    act = bpy.data.actions.new("Idle_PhoneHold")
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = act
    if hasattr(act, "slots"):
        slots = list(act.slots)
        if slots:
            arm.animation_data.action_slot = slots[0]
    for frame, swing in frames:
        pose(arm, swing)
        for pb in arm.pose.bones:
            pb.keyframe_insert("rotation_quaternion", frame=frame)
            pb.keyframe_insert("location", frame=frame)
    fcurves = collect_fcurves(act)
    for fc in fcurves:
        for kp in fc.keyframe_points:
            kp.interpolation = "BEZIER"
    print("ACTION", act.name, "end", LOOP_END, "fcurves", len(fcurves))
    return act


def collect_fcurves(act):
    """Blender 4.4 起 Action 改为分层结构，fcurves 挂在 channelbag 上。"""
    if hasattr(act, "fcurves"):
        return list(act.fcurves)
    out = []
    for layer in act.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                out.extend(bag.fcurves)
    return out


def deform_center(obj):
    """形变后的网格中心，骨骼形变不改变 matrix_world，只能读求值网格。"""
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    total = Vector((0, 0, 0))
    for v in me.vertices:
        total += ev.matrix_world @ v.co
    center = total / max(1, len(me.vertices))
    ev.to_mesh_clear()
    return center


def setup_render():
    sc = bpy.context.scene
    try:
        sc.render.engine = "BLENDER_EEVEE_NEXT"
    except Exception:
        sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = 760
    sc.render.resolution_y = 900
    sc.view_settings.view_transform = "Standard"

    light = bpy.data.lights.new("Key", type="SUN")
    light.energy = 4.0
    lo = bpy.data.objects.new("Key", light)
    sc.collection.objects.link(lo)
    lo.rotation_euler = (math.radians(55), 0, math.radians(-40))

    world = bpy.data.worlds.new("W")
    sc.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.86, 0.87, 0.89, 1)
    bg.inputs[1].default_value = 1.1

    cd = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def shoot(name, view):
    sc = bpy.context.scene
    cam = sc.camera
    target = Vector((0, 0, 1.15))
    if view == "front":
        cam.location = (0.0, -3.1, 1.15)
    else:
        cam.location = (-1.5, -2.4, 1.55)
    look = target - cam.location
    cam.rotation_euler = look.to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 62
    sc.render.filepath = PREVIEW + "/" + name
    bpy.ops.render.render(write_still=True)
    print("RENDERED", sc.render.filepath)


def main():
    select_variant()
    ensure_dir(PREVIEW)
    ensure_dir(OUT_DIR)
    bpy.ops.wm.read_factory_settings(use_empty=True)

    mats = {"skin": make_material("CampusColor")}
    mats["cloth"] = mats["skin"]

    arm, meshes = build_body(mats)
    print("BUILT", TAG, "parts", len(meshes), "bones", len(arm.data.bones))

    hand_dir, palm, center = rest_frame(arm)
    phone = attach_phone(arm, hand_dir, palm, center)
    rest_rot = arm.matrix_world.to_3x3()
    n0 = screen_normal_world(phone)
    p0 = (rest_rot @ palm).normalized()
    print("RESTSCREEN", tuple(round(v, 2) for v in n0), "rest_palm", tuple(round(v, 2) for v in p0), "dot", round(n0.dot(p0), 2))
    print("PHONE_REST center", tuple(round(v, 3) for v in center))

    pose(arm)
    hw = arm.matrix_world @ arm.pose.bones[SIDE + "HandMiddle1"].head
    hp = deform_center(phone)
    hd = arm.matrix_world @ arm.pose.bones["Head"].head
    hips = arm.matrix_world @ arm.pose.bones["Hips"].head
    print("CHECK hand", tuple(round(v, 3) for v in hw))
    print("CHECK phone", tuple(round(v, 3) for v in hp))
    print("CHECK head", tuple(round(v, 3) for v in hd))
    print("CHECK phone_height", round(hd.z - hp.z, 3), "phone_to_head", round((hd - hp).length, 3))
    print("CHECK hips", tuple(round(v, 3) for v in hips), "elbow", elbow_angle(arm))
    rot3 = arm.matrix_world.to_3x3()
    front = (rot3 @ Vector((0.0, 0.0, 1.0))).normalized()
    screen_n = screen_normal_world(phone)
    fore_w = (rot3 @ (arm.pose.bones[SIDE + "ForeArm"].tail - arm.pose.bones[SIDE + "ForeArm"].head)).normalized()
    hand_w = (rot3 @ (arm.pose.bones[SIDE + "Hand"].tail - arm.pose.bones[SIDE + "Hand"].head)).normalized()
    print("CHECK screen_normal", tuple(round(v, 2) for v in screen_n), "screen_to_front_dot", round(screen_n.dot(front), 2))
    palm_w = (rot3 @ pose_palm_normal(arm)).normalized()
    print("CHECK palm_sign", PALM_SIGN, "palm_world", tuple(round(v, 2) for v in palm_w), "screen_vs_palm", round(screen_n.dot(palm_w), 2))
    print("CHECK wrist_bend", round(math.degrees(fore_w.angle(hand_w)), 1))
    print("CHECK phone_to_hand", round((hp - hw).length, 3))

    keyframe(arm, [
        (1, -SWING_DEG),
        (13, SWING_DEG),
        (25, -SWING_DEG),
        (37, SWING_DEG),
        (LOOP_END, -SWING_DEG),
    ])

    sc = bpy.context.scene
    sc.render.fps = FPS
    sc.frame_start = 1
    sc.frame_end = LOOP_END

    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    for m in meshes + [phone]:
        m.select_set(True)
    bpy.context.view_layer.objects.active = arm
    path = OUT_DIR + "/" + TAG + ".fbx"
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1,
        add_leaf_bones=False,
        mesh_smooth_type="FACE",
        path_mode="AUTO",
        axis_forward="-Z",
        axis_up="Y",
    )
    print("EXPORTED", path)
    bpy.ops.wm.save_as_mainfile(filepath=OUT_DIR + "/" + TAG + ".blend")

    setup_render()
    sc.frame_set(1)
    shoot(PREVIEW_NAME + "_front.png", "front")
    shoot(PREVIEW_NAME + "_three_quarter.png", "tq")


main()
