import mcp_client as c, json, time, os

def call(name, args, timeout=120):
    msgs = c.call("tools/call", {"name": name, "arguments": args}, timeout=timeout)
    for m in msgs:
        if "result" in m:
            r = m["result"]
            txt = r.get("content", [{}])[0].get("text") if r.get("content") else None
            try: return json.loads(txt)
            except Exception: return txt
        if "error" in m:
            return {"error": m["error"]}
    return None

def state():
    msgs = c.call("resources/read", {"uri": "mcpforunity://editor/state"})
    for m in msgs:
        if "result" in m:
            return json.loads(m["result"]["contents"][0]["text"])["data"]
    return None

def wait_play(target, timeout=30):
    t0 = time.time()
    while time.time() - t0 < timeout:
        s = state()
        if s and s["editor"]["play_mode"]["is_playing"] == target and not s["editor"]["play_mode"]["is_changing"]:
            return True, round(time.time()-t0, 2)
        time.sleep(0.5)
    return False, None

def shot(name):
    p = "D:/unity/dashres/recovery/reports/screenshots_gui/" + name
    r = call("execute_code", {"action": "execute", "code": 'ScreenCapture.CaptureScreenshot("%s"); return Screen.width + "x" + Screen.height;' % p})
    return p, r
