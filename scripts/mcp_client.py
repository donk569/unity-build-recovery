import sys, json, urllib.request, os, re
URL="http://127.0.0.1:8080/mcp"
SID_FILE=os.path.join(os.path.dirname(os.path.abspath(__file__)),"sid.txt")

def post(payload, sid=None, timeout=600):
    headers={"Content-Type":"application/json","Accept":"application/json, text/event-stream"}
    if sid: headers["Mcp-Session-Id"]=sid
    req=urllib.request.Request(URL,data=json.dumps(payload).encode(),headers=headers,method="POST")
    with urllib.request.urlopen(req,timeout=timeout) as r:
        sid_out=r.headers.get("mcp-session-id") or sid
        body=r.read().decode("utf-8","replace")
    # parse SSE
    msgs=[]
    for chunk in body.split("\n\n"):
        data="\n".join(line[5:].strip() for line in chunk.splitlines() if line.startswith("data:"))
        if data:
            try: msgs.append(json.loads(data))
            except: pass
    if not msgs and body.strip():
        try: msgs.append(json.loads(body))
        except: pass
    return msgs, sid_out

def ensure_sid():
    if os.path.exists(SID_FILE):
        return open(SID_FILE).read().strip()
    msgs,sid=post({"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"wb-agent","version":"0.1"}}})
    open(SID_FILE,"w").write(sid)
    post({"jsonrpc":"2.0","method":"notifications/initialized"},sid)
    return sid

def call(method, params=None, timeout=600):
    sid=ensure_sid()
    req={"jsonrpc":"2.0","id":2,"method":method}
    if params is not None: req["params"]=params
    msgs,_=post(req,sid,timeout)
    return msgs

if __name__=="__main__":
    cmd=sys.argv[1]
    try:
        if cmd=="list-tools":
            msgs=call("tools/list")
            for m in msgs:
                if "result" in m:
                    for t in m["result"].get("tools",[]):
                        print(t["name"],"::",(t.get("description") or "").split("\n")[0][:140])
        elif cmd=="list-resources":
            msgs=call("resources/list")
            for m in msgs:
                if "result" in m:
                    for r in m["result"].get("resources",[]):
                        print(r.get("uri"),"|",r.get("name"),"|",(r.get("description") or "")[:80])
        elif cmd=="read":
            msgs=call("resources/read",{"uri":sys.argv[2]})
            for m in msgs: print(json.dumps(m,ensure_ascii=False)[:6000])
        elif cmd=="prompt":
            msgs=call("prompts/get",{"name":sys.argv[2],"arguments":json.loads(sys.argv[3]) if len(sys.argv)>3 else {}})
            for m in msgs: print(json.dumps(m,ensure_ascii=False)[:8000])
        elif cmd=="call":
            args=json.loads(sys.argv[3]) if len(sys.argv)>3 else {}
            msgs=call("tools/call",{"name":sys.argv[2],"arguments":args},timeout=int(os.environ.get("MCP_TIMEOUT","600")))
            for m in msgs: print(json.dumps(m,ensure_ascii=False)[:12000])
        elif cmd=="schema":
            msgs=call("tools/list")
            for m in msgs:
                if "result" in m:
                    for t in m["result"].get("tools",[]):
                        if t["name"]==sys.argv[2]: print(json.dumps(t,ensure_ascii=False,indent=1)[:6000])
        else:
            print("unknown cmd")
    except Exception as e:
        print("ERR",repr(e))
