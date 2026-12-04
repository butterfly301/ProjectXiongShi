"""比例闸门：给三视图打标尺 + 量两个稳定可测的比值，出 PASS/FAIL。

为什么不自动判「头身比」：
  找颈部最窄处、找宽度曲线第一个峰，这些方法在帽子、发髻、竖领上都会跑偏。
  同一张图换一个窗口就能差出整整一个头身，我在这上面量错过三次。
  头身比没有可靠的纯几何解法，所以这脚本不假装能测，改成打标尺图让人眼读。

自动只做两件稳定的事，这两个量几乎不受发型和帽子影响：

  1. 头宽 / 身高   —— 筛「大头」。真人成年男性约 8.5%-10%（含头发），
     卡通角色普遍 13% 以上。这个比例骗不了人。
  2. 下摆分开处 / 身高 —— 筛「吃腿」。衣摆越长，观感腿越短。
     超过 55% 就一定显腿短，因为观感腿长等于 100 减去这个数。

头身比请打开生成的 _gate_*.png，按 5% 刻度线读下巴的位置：
  下巴在 13% → 7.7 头身；在 11% → 9 头身；在 16% → 6.2 头身（偏卡通）。

用法：
  python prop_gate.py 图1.png [图2.png ...]
  退出码 0 = 全 PASS，2 = 有 FAIL。
"""

import os
import sys

from PIL import Image, ImageDraw, ImageFont

# ---------- 判据 ----------
HEAD_W_OK = (0.075, 0.110)   # 头宽/身高，超出上限就是大头
HEM_MAX = 55.0               # 下摆分开处不得超过身高 55%
HEAD_ZONE = 0.10             # 头宽只取头顶以下 10%，再往下 A-pose 的手臂就外展了
THRESH = 235                 # 灰度低于此值算人物
STEP = 5                     # 标尺间隔，百分比
GAP_RATIO = 0.012            # 两腿之间的空隙至少占身高 1.2%，否则是贴身高光缝
TOLERATE_ROWS = 3            # 腿间缝隙中间断几行不算断开（绑腿、鞋帮）
SPLIT_RANGE = (0.35, 0.92)   # 找下摆时排除鞋底和头顶

FONT_CANDIDATES = [
    "C:/Windows/Fonts/msyh.ttc",
    "C:/Windows/Fonts/simhei.ttf",
]


def load_font(size):
    for f in FONT_CANDIDATES:
        if os.path.exists(f):
            try:
                return ImageFont.truetype(f, size)
            except OSError:
                continue
    return ImageFont.load_default()


def build_mask(im):
    g = im.convert("L")
    w, h = g.size
    px = g.load()
    return [[1 if px[x, y] < THRESH else 0 for x in range(w)] for y in range(h)]


def bounds_of(mask, w, h):
    rows = [y for y in range(h) if any(mask[y])]
    if not rows:
        return None
    top, bottom = rows[0], rows[-1]
    cols = [x for x in range(w) if any(mask[y][x] for y in range(top, bottom + 1))]
    if not cols:
        return None
    return top, bottom, cols[0], cols[-1]


def row_span(mask, y, x0, x1):
    xs = [x for x in range(x0, x1 + 1) if mask[y][x]]
    return (max(xs) - min(xs) + 1) if xs else 0


def center_gap(mask, y, cx, tol):
    """中轴附近的空白段宽度。

    不能取整行最大空白段：A-pose 手臂和躯干之间有一大片空隙，比腿缝宽得多，
    整行取最大值会一路把分叉点找到腰上。腿缝一定穿过身体中轴，所以只在
    cx 附近找，找到了再向两侧扩展成完整的一段。
    """
    if mask[y][cx]:
        return 0
    left = cx
    while left > cx - tol * 6 and left > 0 and not mask[y][left - 1]:
        left -= 1
    right = cx
    while right < cx + tol * 6 and not mask[y][right + 1]:
        right += 1
    return right - left + 1


def analyze(path):
    im = Image.open(path).convert("RGB")
    w, h = im.size
    mask = build_mask(im)
    b = bounds_of(mask, w, h)
    if b is None:
        return None
    top, bottom, x0, x1 = b
    H = bottom - top + 1

    zone = int(H * HEAD_ZONE)
    head_w = max(row_span(mask, top + i, x0, x1) for i in range(zone))

    # 从下往上，一路跟着腿间缝隙走，缝隙断掉的那一行就是分叉点（裆线或衣摆下缘）
    need = H * GAP_RATIO
    cx = (x0 + x1) // 2
    tol = int((x1 - x0) * 0.06) + 2
    lo_y = top + int(H * SPLIT_RANGE[0])
    hi_y = top + int(H * SPLIT_RANGE[1])
    split_y, miss = None, 0
    for y in range(hi_y, lo_y - 1, -1):
        if center_gap(mask, y, cx, tol) >= need:
            split_y, miss = y, 0
        else:
            miss += 1
            if miss >= TOLERATE_ROWS:
                break

    return im, {
        "path": path,
        "H": H,
        "top": top,
        "x0": x0,
        "x1": x1,
        "head_w": head_w,
        "head_w_ratio": head_w / H,
        "split_pct": ((split_y - top) / H * 100) if split_y else None,
    }


def draw_ruler(im, res, out_path):
    top, H, x0, x1 = res["top"], res["H"], res["x0"], res["x1"]
    pad = 56
    canvas = Image.new("RGB", (im.width + pad * 2, im.height + 24), (255, 255, 255))
    canvas.paste(im, (pad, 12))
    d = ImageDraw.Draw(canvas)
    font = load_font(17)
    small = load_font(14)
    X0, X1, T = x0 + pad, x1 + pad, top + 12

    for pct in range(0, 101, STEP):
        y = T + int(H * pct / 100)
        if pct % 25 == 0:
            col, wid = (200, 30, 30), 2
        else:
            col, wid = (130, 175, 220), 1
        d.line([(X0 - 14, y), (X1 + 14, y)], fill=col, width=wid)
        d.text((12, y - 9), str(pct), fill=col, font=font)

    y50 = T + int(H * 0.5)
    d.line([(X0 - 14, y50), (X1 + 14, y50)], fill=(30, 120, 200), width=2)
    d.text((X1 + 22, y50 - 9), "crotch", fill=(30, 120, 200), font=small)

    if res["head_w"]:
        y = T + int(H * 0.04)
        half = res["head_w"] // 2
        cx = (X0 + X1) // 2
        d.line([(cx - half, y), (cx + half, y)], fill=(20, 150, 90), width=3)
        d.text((cx + half + 8, y - 8), "head width", fill=(20, 150, 90), font=small)

    canvas.save(out_path)


def verdict(res):
    lines, ok = [], True

    r = res["head_w_ratio"]
    lo, hi = HEAD_W_OK
    good = lo <= r <= hi
    ok = ok and good
    tag = "PASS" if good else ("大头" if r > hi else "头偏窄，注意肩宽")
    lines.append("头宽/身高 {:.1f}%（合格 {:.0f}-{:.0f}%）{}".format(r * 100, lo * 100, hi * 100, tag))

    sp = res["split_pct"]
    if sp is None:
        lines.append("下摆分开处：量不出")
        ok = False
    else:
        good = sp <= HEM_MAX
        ok = ok and good
        body = "下摆分开处 身高 {:.1f}%（上限 {:.0f}%）{}".format(
            sp, HEM_MAX, "PASS" if good else "FAIL")
        if sp > 52:
            body += " — 观感腿长只剩 {:.0f}%，衣摆把腿吃掉了".format(100 - sp)
        lines.append(body)
    return ok, lines


def main(paths):
    if not paths:
        print(__doc__)
        return 1
    all_ok = True
    for p in paths:
        got = analyze(p)
        if got is None:
            print("[跳过] {} 没有人物像素".format(p))
            all_ok = False
            continue
        im, res = got
        out = os.path.join(os.path.dirname(p), "_gate_" + os.path.basename(p))
        draw_ruler(im.copy(), res, out)
        ok, lines = verdict(res)
        all_ok = all_ok and ok
        print("\n{}  身高 {}px  标尺图 -> {}".format(os.path.basename(p), res["H"], out))
        for ln in lines:
            print("  " + ln)
    print("\n总判定：" + ("PASS" if all_ok else "FAIL"))
    return 0 if all_ok else 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
