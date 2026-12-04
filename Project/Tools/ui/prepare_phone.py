"""Prepare native phone UI artwork and data from the HTML design reference."""

from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import json
import math
import re
import shutil
import subprocess
import urllib.request
import xml.etree.ElementTree as ET

from fontTools.pens.recordingPen import RecordingPen
from fontTools.svgLib.path import parse_path
from PIL import Image, ImageColor, ImageDraw

PROJECT = Path(__file__).resolve().parents[2]
SOURCE = PROJECT / "ArtSource" / "UI"
OUTPUT = PROJECT / "Client" / "Assets" / "UI" / "Phone"
ART = OUTPUT / "Art"
FONTS = OUTPUT / "Fonts"
DATA_PATH = SOURCE / "Unity" / "PhoneData.json"

NODE_EXPORT = r'''
const fs = require('fs');
const vm = require('vm');
const html = fs.readFileSync(process.argv[1], 'utf8');
const data = html.slice(html.indexOf('const ICONS='), html.indexOf('let state;'));
const pictures = html.slice(html.indexOf('function avatar('), html.indexOf('function header('));
const result = vm.runInNewContext(data + pictures + `;
JSON.stringify({
 demo: DEMO,
 icons: ICONS,
 avatars: Object.fromEntries([...Object.keys(DEMO.people), 'orders', 'market', 'ghost'].map(id => [id, avatar(id)])),
 products: Object.fromEntries(DEMO.products.map(item => [item.art, productArt(item.art)]))
})`);
process.stdout.write(result);
'''


def contours(path_data):
    pen = RecordingPen()
    parse_path(path_data, pen)
    result = []
    current = []
    position = None
    for operation, arguments in pen.value:
        if operation == "moveTo":
            if current:
                result.append(current)
            position = arguments[0]
            current = [position]
        elif operation == "lineTo":
            position = arguments[0]
            current.append(position)
        elif operation == "curveTo":
            start = position
            first, second, end = arguments
            for step in range(1, 13):
                t = step / 12
                u = 1 - t
                current.append(tuple(u ** 3 * start[k] + 3 * u * u * t * first[k] + 3 * u * t * t * second[k] + t ** 3 * end[k] for k in (0, 1)))
            position = end
        elif operation == "qCurveTo":
            start = position
            control, end = arguments
            for step in range(1, 13):
                t = step / 12
                u = 1 - t
                current.append(tuple(u * u * start[k] + 2 * u * t * control[k] + t * t * end[k] for k in (0, 1)))
            position = end
        elif operation == "closePath":
            current.append(current[0])
            result.append(current)
            current = []
        elif operation == "endPath":
            result.append(current)
            current = []
        else:
            raise ValueError(operation)
    if current:
        result.append(current)
    return result


def shape_paths(element):
    tag = element.tag.split("}")[-1]
    a = element.attrib
    if tag == "path":
        return contours(a["d"])
    if tag == "circle" or tag == "ellipse":
        cx = float(a.get("cx", 0))
        cy = float(a.get("cy", 0))
        rx = float(a["r"] if tag == "circle" else a["rx"])
        ry = float(a["r"] if tag == "circle" else a["ry"])
        return [[(cx + rx * math.cos(i * math.tau / 48), cy + ry * math.sin(i * math.tau / 48)) for i in range(49)]]
    if tag == "line":
        return [[(float(a["x1"]), float(a["y1"])), (float(a["x2"]), float(a["y2"]))]]
    if tag == "polyline" or tag == "polygon":
        values = [float(value) for value in a["points"].replace(",", " ").split()]
        points = list(zip(values[::2], values[1::2]))
        if tag == "polygon":
            points.append(points[0])
        return [points]
    if tag == "rect":
        x, y = float(a.get("x", 0)), float(a.get("y", 0))
        width, height = float(a["width"]), float(a["height"])
        radius = float(a.get("rx", 0))
        if radius == 0:
            return [[(x, y), (x + width, y), (x + width, y + height), (x, y + height), (x, y)]]
        return contours(f"M{x + radius} {y}H{x + width - radius}A{radius} {radius} 0 0 1 {x + width} {y + radius}V{y + height - radius}A{radius} {radius} 0 0 1 {x + width - radius} {y + height}H{x + radius}A{radius} {radius} 0 0 1 {x} {y + height - radius}V{y + radius}A{radius} {radius} 0 0 1 {x + radius} {y}Z")
    return []


def svg_icon(name, markup, width):
    root = ET.fromstring(markup)
    paths = []
    for element in root.iter():
        paths.extend(shape_paths(element))
    return {"name": name, "width": width, "paths": [{"points": [{"x": round(x, 4), "y": round(y, 4)} for x, y in path]} for path in paths]}


def paint_svg(markup, target, size=(256, 256)):
    root = ET.fromstring(markup)
    image = Image.new("RGBA", size)
    painter = ImageDraw.Draw(image)
    view_box = [float(value) for value in root.attrib.get("viewBox", "0 0 64 64").split()]
    scale = size[0] / view_box[2]

    def paint(element, inherited):
        style = dict(inherited)
        style.update(element.attrib)
        for points in shape_paths(element):
            xy = [(x * scale, y * scale) for x, y in points]
            fill = style.get("fill", "#000000")
            stroke = style.get("stroke", "none")
            if fill != "none" and len(xy) >= 3:
                painter.polygon(xy, fill=ImageColor.getrgb(fill))
            if stroke != "none" and len(xy) >= 2:
                line_width = round(float(style.get("stroke-width", 1)) * scale)
                painter.line(xy, fill=ImageColor.getrgb(stroke), width=line_width, joint="curve")
        for child in element:
            paint(child, style)

    paint(root, {})
    image.save(target)


def download_font(name):
    filename = f"NotoSansCJKsc-{name}.otf"
    url = f"https://raw.githubusercontent.com/notofonts/noto-cjk/main/Sans/OTF/SimplifiedChinese/{filename}"
    request = urllib.request.Request(url, headers={"User-Agent": "CampusRunSimulator-UI"})
    with urllib.request.urlopen(request, timeout=60) as response:
        (FONTS / filename).write_bytes(response.read())
    return filename


def main():
    ART.mkdir(parents=True, exist_ok=True)
    FONTS.mkdir(parents=True, exist_ok=True)
    DATA_PATH.parent.mkdir(parents=True, exist_ok=True)
    payload = json.loads(subprocess.check_output(["node", "-e", NODE_EXPORT, str(SOURCE / "Phone.html")]).decode("utf-8"))
    demo = payload["demo"]
    icons = [svg_icon(name, '<svg viewBox="0 0 24 24">' + markup + '</svg>', 1.8) for name, markup in payload["icons"].items()]
    for filename in sorted((SOURCE / "Assets" / "Icons").glob("*.svg")):
        icons.append(svg_icon(filename.stem, filename.read_text(encoding="utf-8"), 2.0))
    for name, svg in payload["avatars"].items():
        paint_svg(svg, ART / f"avatar-{name}.png")
    for name, svg in payload["products"].items():
        paint_svg(svg, ART / f"product-{name}.png")
    html = (SOURCE / "Phone.html").read_text(encoding="utf-8")
    run_map = re.search(r'<svg class="run-map".*?</svg>', html, re.DOTALL).group(0)
    paint_svg(run_map, ART / "run-map.png", (1005, 474))
    for name in ("qing-campus-day", "qing-shoe-ad", "qing-night-run", "qing-stretch"):
        shutil.copy2(SOURCE / "Assets" / f"{name}.png", ART / f"{name}.png")
    shutil.copy2(SOURCE / "Assets" / "Icons" / "LICENSE.txt", ART / "Icons-LICENSE.txt")

    data = {
        "semester": demo["semester"],
        "articles": [{**article, "id": key, "details": [{"label": pair[0], "value": pair[1]} for pair in article["details"]]} for key, article in demo["campus"]["articles"].items()],
        "services": demo["campus"]["services"],
        "contacts": demo["contacts"],
        "products": demo["products"],
        "orders": demo["orders"],
        "records": demo["records"],
        "notices": demo["notices"],
        "ledger": demo["ledger"]["daily"],
        "threads": [{"id": key, "messages": value} for key, value in demo["threadMessages"].items()],
        "replies": [{"id": key, "phrases": value} for key, value in demo["replies"].items()],
        "icons": icons,
    }
    DATA_PATH.write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    with ThreadPoolExecutor(max_workers=2) as pool:
        fonts = list(pool.map(download_font, ("Regular", "Bold")))
    with urllib.request.urlopen("https://raw.githubusercontent.com/notofonts/noto-cjk/main/Sans/LICENSE", timeout=30) as response:
        (FONTS / "LICENSE.txt").write_bytes(response.read())
    print(json.dumps({"data": str(DATA_PATH), "art": str(ART), "fonts": fonts, "icons": len(icons)}, ensure_ascii=False))


if __name__ == "__main__":
    main()
