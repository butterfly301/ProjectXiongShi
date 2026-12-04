"""极简 CDP 客户端，直连本地 Chrome 调试端口，不依赖 agent-browser。

用法：
  python cdp.py nav <url>
  python cdp.py eval "<js>"
  python cdp.py shot <out.png>
  python cdp.py files <selector> <file1> [file2 ...]
"""

import base64
import json
import sys
import time

import requests
import websocket

PORT = 9222
_id = [0]


def page_target(prefer=None):
    tabs = requests.get(f"http://127.0.0.1:{PORT}/json/list", timeout=10).json()
    pages = [t for t in tabs if t.get("type") == "page"]
    if prefer:
        for t in pages:
            if prefer in t.get("url", ""):
                return t
    return pages[0]


def connect(prefer=None):
    t = page_target(prefer)
    ws = websocket.create_connection(t["webSocketDebuggerUrl"], timeout=90, max_size=64 * 1024 * 1024)
    return ws, t


def call(ws, method, params=None, timeout=90):
    _id[0] += 1
    mid = _id[0]
    ws.send(json.dumps({"id": mid, "method": method, "params": params or {}}))
    end = time.time() + timeout
    while time.time() < end:
        msg = json.loads(ws.recv())
        if msg.get("id") == mid:
            if "error" in msg:
                raise RuntimeError(msg["error"])
            return msg.get("result", {})
    raise TimeoutError(method)


def ev(ws, expr, await_promise=False):
    r = call(ws, "Runtime.evaluate", {
        "expression": expr,
        "returnByValue": True,
        "awaitPromise": await_promise,
    })
    res = r.get("result", {})
    if r.get("exceptionDetails"):
        return {"error": r["exceptionDetails"].get("text")}
    return res.get("value")


def shot(ws, path):
    r = call(ws, "Page.captureScreenshot", {"format": "png"})
    with open(path, "wb") as f:
        f.write(base64.b64decode(r["data"]))
    print(path)


def main():
    cmd = sys.argv[1]
    ws, t = connect("tripo")
    if cmd == "nav":
        call(ws, "Page.enable")
        call(ws, "Page.navigate", {"url": sys.argv[2]})
        time.sleep(6)
        print(ev(ws, "document.title + ' | ' + location.href"))
    elif cmd == "eval":
        print(json.dumps(ev(ws, sys.argv[2]), ensure_ascii=False))
    elif cmd == "shot":
        shot(ws, sys.argv[2])
    elif cmd == "files":
        r = call(ws, "DOM.getDocument", {"depth": -1})
        root = r["root"]["nodeId"]
        q = call(ws, "DOM.querySelector", {"nodeId": root, "selector": sys.argv[2]})
        node = q["nodeId"]
        if not node:
            raise SystemExit("selector 没命中")
        call(ws, "DOM.setFileInputFiles", {"nodeId": node, "files": sys.argv[3:]})
        print("uploaded", len(sys.argv) - 3)
    elif cmd == "dl":
        path = sys.argv[2]
        try:
            call(ws, "Browser.setDownloadBehavior", {
                "behavior": "allow", "downloadPath": path, "eventsEnabled": True,
            })
        except Exception:
            call(ws, "Page.setDownloadBehavior", {"behavior": "allow", "downloadPath": path})
        print("download ->", path)
    elif cmd == "chooser":
        # 用法: chooser <x> <y> <file...>
        # 先拦截文件选择框，再点坐标，拿到动态创建的 input 后直接塞文件
        call(ws, "Page.enable")
        call(ws, "Page.setInterceptFileChooserDialog", {"enabled": True})
        x, y = float(sys.argv[2]), float(sys.argv[3])
        for t in ("mousePressed", "mouseReleased"):
            call(ws, "Input.dispatchMouseEvent", {
                "type": t, "x": x, "y": y, "button": "left", "clickCount": 1,
            })
            time.sleep(0.08)
        end = time.time() + 20
        node = None
        while time.time() < end:
            try:
                msg = json.loads(ws.recv())
            except Exception:
                break
            if msg.get("method") == "Page.fileChooserOpened":
                node = msg["params"].get("backendNodeId")
                break
        if node is None:
            print("no chooser")
        else:
            call(ws, "DOM.setFileInputFiles", {"backendNodeId": node, "files": sys.argv[4:]})
            print("uploaded via chooser", len(sys.argv) - 4)
        call(ws, "Page.setInterceptFileChooserDialog", {"enabled": False})
    elif cmd == "jsfile":
        with open(sys.argv[2], encoding="utf-8") as f:
            src = f.read()
        print(json.dumps(ev(ws, src), ensure_ascii=False))
    elif cmd == "click":
        x, y = float(sys.argv[2]), float(sys.argv[3])
        for t in ("mousePressed", "mouseReleased"):
            call(ws, "Input.dispatchMouseEvent", {
                "type": t, "x": x, "y": y, "button": "left", "clickCount": 1,
            })
            time.sleep(0.08)
        print("clicked", x, y)
    elif cmd == "inputs":
        r = call(ws, "Runtime.evaluate", {
            "expression": "JSON.stringify(Array.from(document.querySelectorAll('input[type=file]')).map((e,i)=>({i,accept:e.accept,multiple:e.multiple})))",
            "returnByValue": True,
        })
        print(r["result"]["value"])
    ws.close()


if __name__ == "__main__":
    main()
