# pyright: reportMissingImports=false, reportAttributeAccessIssue=false, reportOptionalMemberAccess=false
"""重新导入导出的 FBX，确认骨架、动画和手机跟随都成立。

用法：
    blender -b -P verify_phone_student.py
"""


import math
import os

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(os.path.dirname(HERE))
NPC = PROJECT + "/ArtSource/NPC/PhoneStudent.fbx"
PHONE = PROJECT + "/ArtSource/Props/CampusPhone.fbx"


def center_of(obj):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    total = Vector((0, 0, 0))
    for v in me.vertices:
        total += ev.matrix_world @ v.co
    out = total / max(1, len(me.vertices))
    ev.to_mesh_clear()
    return out


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=NPC, use_anim=True)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    print("ARM", arm.name, "bones", len(arm.data.bones))
    print("MESHES", len(meshes), [m.name for m in meshes])
    print("ACTIONS", [a.name for a in bpy.data.actions])
    print("MATERIALS", sorted({s.material.name for m in meshes for s in m.material_slots if s.material}))

    phone = next(m for m in meshes if m.name.endswith("_Phone"))
    mods = [m.type for m in phone.modifiers]
    groups = [g.name for g in phone.vertex_groups]
    print("PHONE groups", groups, "modifiers", mods)
    dims = tuple(round(v, 4) for v in phone.dimensions)
    print("PHONE name", phone.name, "dims_m", dims, "verts", len(phone.data.vertices))

    act = bpy.data.actions[0]
    if arm.animation_data is None:
        arm.animation_data_create()
    arm.animation_data.action = act
    if hasattr(act, "slots"):
        slots = list(act.slots)
        if slots:
            arm.animation_data.action_slot = slots[0]

    sc = bpy.context.scene
    sc.render.fps = 24
    marks = {}
    for f in (1, 13, 25, 37, 49):
        sc.frame_set(f)
        bpy.context.view_layer.update()
        c = center_of(phone)
        h = arm.matrix_world @ arm.pose.bones["Head"].head
        marks[f] = c
        print("FRAME", f, "phone", tuple(round(v, 3) for v in c),
              "to_head", round((h - c).length, 3))
    loop_err = (marks[49] - marks[1]).length
    travel = (marks[13] - marks[1]).length
    print("LOOP frame1_to_49", round(loop_err, 5), "motion_1_to_13", round(travel, 4))

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=PHONE)
    p = next(o for o in bpy.data.objects if o.type == "MESH")
    print("PROP dims_m", tuple(round(v, 4) for v in p.dimensions),
          "slots", [s.material.name for s in p.material_slots if s.material],
          "tris", len(p.data.loop_triangles) or len(p.data.polygons))


main()
