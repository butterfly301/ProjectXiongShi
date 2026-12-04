"""把 Tripo 的 metallic + roughness 两张图合成 URP Lit 需要的 _MetallicGlossMap。

URP Lit 的 _MetallicGlossMap 通道约定：
  R = Metallic
  G = Occlusion（这里填 1，不做 AO）
  B = Detail Mask（填 1）
  A = Smoothness = 1 - Roughness

用法：
  python make_metallic_gloss.py <fbm 目录>
"""

import os
import sys

import numpy as np
from PIL import Image


def find(d, key):
    for f in os.listdir(d):
        if key in f.lower():
            return os.path.join(d, f)
    return None


def main(fbm):
    metal_p = find(fbm, "metallic")
    rough_p = find(fbm, "roughness")
    if not metal_p or not rough_p:
        raise SystemExit("缺少 metallic 或 roughness 贴图")

    metal = Image.open(metal_p).convert("L")
    rough = Image.open(rough_p).convert("L")
    if metal.size != rough.size:
        rough = rough.resize(metal.size, Image.LANCZOS)

    m = np.asarray(metal, dtype=np.float32) / 255.0
    r = np.asarray(rough, dtype=np.float32) / 255.0

    out = np.ones((m.shape[0], m.shape[1], 4), dtype=np.float32)
    out[..., 0] = m
    out[..., 3] = 1.0 - r

    img = Image.fromarray((out * 255.0).round().astype(np.uint8), "RGBA")
    base = os.path.basename(os.path.normpath(fbm)).replace(".fbm", "")
    dest = os.path.join(fbm, base + "_MetallicGloss.png")
    img.save(dest)

    print("metallic 均值 %.3f  粗糙度均值 %.3f  光滑度均值 %.3f"
          % (m.mean(), r.mean(), (1 - r).mean()))
    print("输出:", dest, img.size)


main(sys.argv[1])
