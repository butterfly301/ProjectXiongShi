"""把三视图横排切成四张方图：正面、左侧、背面、右侧。

右侧由左侧水平镜像得到。切分靠非白像素的列投影找人物区间，输出统一画布，纯白填充。
"""

import sys
from pathlib import Path

from PIL import Image

THRESH = 235
MIN_RUN = 0.04
PAD = 1.12
OUT = 996


def figure_runs(img):
    w, h = img.size
    px = img.convert("RGB").load()
    occ = [0] * w
    for x in range(w):
        for y in range(h):
            r, g, b = px[x, y]
            if (r + g + b) / 3 < THRESH:
                occ[x] = 1
                break
    runs, start = [], None
    for x in range(w):
        if occ[x] and start is None:
            start = x
        elif not occ[x] and start is not None:
            runs.append((start, x - 1))
            start = None
    if start is not None:
        runs.append((start, w - 1))
    return [r for r in runs if r[1] - r[0] > w * MIN_RUN]


def crop_figure(img, x0, x1):
    w, h = img.size
    px = img.convert("RGB").load()
    ys = [y for y in range(h) if any((sum(px[x, y]) / 3) < THRESH for x in range(x0, x1 + 1))]
    return img.crop((x0, ys[0], x1 + 1, ys[-1] + 1))


def to_square(fig):
    w, h = fig.size
    side = int(max(w, h) * PAD)
    canvas = Image.new("RGB", (side, side), (255, 255, 255))
    canvas.paste(fig, ((side - w) // 2, (side - h) // 2))
    return canvas.resize((OUT, OUT), Image.LANCZOS)


def main(src, outdir):
    img = Image.open(src)
    runs = figure_runs(img)
    if len(runs) != 3:
        raise SystemExit(f"期望 3 个人物，实得 {len(runs)} 个：{runs}")
    out = Path(outdir)
    out.mkdir(parents=True, exist_ok=True)

    figs = [to_square(crop_figure(img, a, b)) for a, b in runs]
    figs[0].save(out / "front.png")
    figs[1].save(out / "left.png")
    figs[2].save(out / "back.png")
    figs[1].transpose(Image.FLIP_LEFT_RIGHT).save(out / "right.png")

    for name in ("front", "left", "back", "right"):
        p = out / name / ".."
    print(f"{out}  front / left / back / right  {OUT}x{OUT}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
