"""生成 ithappy 卡通风格长发网格（低模，共用 Color.mat 调色板）。

用法：
    blender -b -P build_long_hair.py -- [输出.fbx]

默认输出到 Client/Assets/GameRes/Models/Hairstyle_Long_001.fbx。

算法：以外层卡通的 Body_010.fbx 头骨为基准，量出每个高度的横截面半径，
沿周向铺一张连续曲面。半径曲线和发梢曲线都在下面两张表里，改表即可调整造型。

导出时顶点保持在 Body_010 的网格空间（不换算到骨骼空间）。在 Unity 里挂到
Head 骨骼下、把局部矩阵设成 Head 的 bindpose 即可贴合，并随头部动作。
"""

import bpy
import bmesh
import math
import sys
from mathutils import Vector, Matrix

PACK = ("E:/1FairyOnTheTree/CampusRunSimulator/Project/Client/Assets/"
        "ithappy/Creative_Characters_FREE/Meshes")
MODELS = ("E:/1FairyOnTheTree/CampusRunSimulator/Project/Client/Assets/"
          "GameRes/Models")
# .blend 存到 ArtSource，别放进 Assets：GameRes 下的资源会被自动加进 Addressable 打包
ART_SOURCE = ("E:/1FairyOnTheTree/CampusRunSimulator/Project/ArtSource/NPC")

OUT = MODELS + "/Hairstyle_Long_001.fbx"
if "--" in sys.argv:
    rest = sys.argv[sys.argv.index("--") + 1:]
    if rest:
        OUT = rest[0]

# (z, x 半轴, 前 y 半轴, 后 y 半轴)，单位米。已含约 14mm 发量，
# 数值来源：在 Body_010 上按高度切片实测头骨横截面，再加发量。
PROFILE = [
    (1.850, 0.000, 0.000, 0.000), (1.830, 0.068, 0.056, 0.075),
    (1.810, 0.092, 0.079, 0.112), (1.790, 0.112, 0.101, 0.139),
    (1.760, 0.112, 0.103, 0.139), (1.720, 0.124, 0.120, 0.153),
    (1.680, 0.137, 0.138, 0.159), (1.640, 0.163, 0.160, 0.157),
    (1.600, 0.163, 0.153, 0.150), (1.560, 0.150, 0.135, 0.150),
    (1.520, 0.148, 0.130, 0.148), (1.480, 0.152, 0.132, 0.150),
    (1.420, 0.166, 0.140, 0.158), (1.350, 0.178, 0.148, 0.166),
    (1.270, 0.186, 0.155, 0.172), (1.190, 0.188, 0.158, 0.174),
    (1.150, 0.182, 0.152, 0.168),
]

# (|theta| 度, 该方向发梢高度)。0 度是正前方（刘海），180 度是正后方。
BOTTOM = [
    (0, 1.690), (25, 1.692), (45, 1.672), (60, 1.630), (75, 1.572),
    (90, 1.498), (105, 1.440), (120, 1.385), (140, 1.345), (160, 1.320),
    (180, 1.312),
]

CY = -0.014     # 头骨中心在 y 上的偏移
LOBES = 6.0     # 发梢分缕的瓣数，必须能整除 360 才不会在接缝处错位
SEG = 56
RINGS = 30
Z_TOP = 1.850
THICKNESS = 0.016
UV_U = 0.829
UV_V_BOTTOM = 0.060
UV_V_TOP = 0.172


def interp_desc(table, z):
    if z >= table[0][0]:
        return table[0][1:]
    if z <= table[-1][0]:
        return table[-1][1:]
    for i in range(len(table) - 1):
        a, b = table[i], table[i + 1]
        if b[0] <= z <= a[0]:
            k = (a[0] - z) / (a[0] - b[0])
            k = k * k * (3 - 2 * k)
            return tuple(a[m] + (b[m] - a[m]) * k for m in range(1, len(a)))
    return table[-1][1:]


def interp_asc(table, x):
    if x <= table[0][0]:
        return table[0][1]
    if x >= table[-1][0]:
        return table[-1][1]
    for i in range(len(table) - 1):
        a, va = table[i]
        b, vb = table[i + 1]
        if a <= x <= b:
            k = (x - a) / (b - a)
            k = k * k * (3 - 2 * k)
            return va + (vb - va) * k
    return table[-1][1]


def smoothstep(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def bottom_at(deg):
    base = interp_asc(BOTTOM, deg)
    amp = 0.005 + 0.008 * smoothstep(40, 85, deg)
    return base + amp * math.cos(math.radians(deg) * LOBES)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def main():
    reset_scene()

    verts, grid = [], [[0] * RINGS for _ in range(SEG)]
    for i in range(SEG):
        th = 2 * math.pi * i / SEG
        deg = math.degrees(th)
        if deg > 180:
            deg -= 360
        zb = bottom_at(abs(deg))
        dx, dy = math.sin(th), -math.cos(th)
        for j in range(RINGS):
            v = j / (RINGS - 1)
            z = Z_TOP + (zb - Z_TOP) * v
            xr, yf, yb = interp_desc(PROFILE, z)
            # 发梢内收一点，从背后看不到内壁
            taper = 1.0 - 0.035 * smoothstep(0.82, 1.0, v)
            grid[i][j] = len(verts)
            verts.append(Vector((
                dx * xr * taper,
                CY + dy * (yf if dy < 0 else yb) * taper,
                z,
            )))

    faces = []
    for i in range(SEG):
        i2 = (i + 1) % SEG
        for j in range(RINGS - 1):
            faces.append((grid[i][j], grid[i2][j], grid[i2][j + 1], grid[i][j + 1]))

    mesh = bpy.data.meshes.new("Hairstyle_Long")
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    mesh.update()
    # 顶点保持 Body_010 的网格空间（就是 Blender 世界坐标，body 对象无变换）。
    # 不要再乘 Head 骨骼矩阵的逆：那个矩阵带缩放、且骨骼轴向约定和 Unity 不一致，
    # 会导致网格被缩成几毫米。Unity 侧挂到 Head 骨骼后，把局部矩阵设成该骨骼的
    # bindpose 即可（bindpose 正是「网格空间 → 骨骼空间」的变换）。

    obj = bpy.data.objects.new("Hairstyle_Long_001", mesh)
    bpy.context.collection.objects.link(obj)

    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = THICKNESS
    sol.offset = 0.0
    sol.use_even_offset = True
    bpy.ops.object.modifier_apply(modifier=sol.name)

    for p in mesh.polygons:
        p.use_smooth = True

    mat = bpy.data.materials.new("Color")
    mat.use_nodes = True
    mesh.materials.append(mat)

    uvl = mesh.uv_layers.new(name="UVMap")
    zs = [v.co.z for v in mesh.vertices]
    zmin, zmax = min(zs), max(zs)
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            z = mesh.vertices[mesh.loops[li].vertex_index].co.z
            t = (z - zmin) / (zmax - zmin) if zmax > zmin else 0.0
            uvl.data[li].uv = (UV_U, UV_V_BOTTOM + (UV_V_TOP - UV_V_BOTTOM) * t)

    bpy.ops.wm.save_as_mainfile(filepath=ART_SOURCE + "/Hairstyle_Long_001.blend")

    # 导出前手动把顶点从 Blender 的 Z-up 转到 Unity 的 Y-up：(x, y, z) -> (x, z, -y)。
    # 导出器只在 FBX 头里声明 Y-up，并不会真的转顶点，Unity 按声明读就会把模型读成躺着的。
    mesh.transform(Matrix.Rotation(math.radians(-90), 4, "X"))

    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=OUT,
        use_selection=True,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        bake_anim=False,
        add_leaf_bones=False,
        mesh_smooth_type="FACE",
        path_mode="AUTO",
        # 必须按场景单位（米）导出，否则 FBX 里 unit=cm 而数值还是米，
        # Unity 会再乘 0.01，模型直接缩成几毫米（这个坑踩过一次）。
        apply_scale_options="FBX_SCALE_UNITS",
    )
    print("EXPORTED", OUT, "verts", len(mesh.vertices), "faces", len(mesh.polygons))


main()
