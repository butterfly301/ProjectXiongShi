"""FBX 校验：骨骼数/命名、三角面、顶点组、动作、尺寸。

用法：
  blender -b -P check_fbx.py -- <a.fbx> [b.fbx ...]

输出每个文件一段：
  BONES: 65  MIXAMORIG: 65
  TRIS: 12374  VERTS: 5795  VGROUPS: 52
  ACTIONS: 0
  HEIGHT: 1.78 m  BBOX_W: 0.60
"""

import sys

import bpy
from mathutils import Vector


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def report(path):
    clear()
    bpy.ops.import_scene.fbx(filepath=path)

    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]

    bones = []
    for a in arms:
        bones += [b.name for b in a.data.bones]
    mix = [b for b in bones if b.lower().startswith("mixamorig")]

    tris = 0
    verts = 0
    vgroups = 0
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for m in meshes:
        m.data.calc_loop_triangles()
        tris += len(m.data.loop_triangles)
        verts += len(m.data.vertices)
        vgroups = max(vgroups, len(m.vertex_groups))
        for v in m.data.vertices:
            w = m.matrix_world @ v.co
            for i in range(3):
                lo[i] = min(lo[i], w[i])
                hi[i] = max(hi[i], w[i])

    acts = [a.name for a in bpy.data.actions]

    print("FILE:", path.split("/")[-1] if "/" in path else path.split("\\")[-1])
    print("BONES: %d  MIXAMORIG: %d" % (len(bones), len(mix)))
    print("TRIS: %d  VERTS: %d  VGROUPS: %d" % (tris, verts, vgroups))
    print("ACTIONS: %d %s" % (len(acts), acts[:12] if acts else ""))
    height = hi.z - lo.z
    print("HEIGHT: %.4f m  BBOX_W: %.4f  Z_MIN: %.4f" % (height, hi.x - lo.x, lo.z))
    if mix:
        print("SAMPLE: " + ", ".join(mix[:6]))
    print("-" * 40)


argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
for p in argv:
    report(p)
