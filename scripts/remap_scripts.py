"""Rewrite `m_Script` references from player-built URP plugin DLLs to official URP package scripts.

Usage:
    python remap_scripts.py --root <recovery root> \
        --cur  <recovered project> \
        --bak  <pre-fix project backup>

Inputs (produced by the two Unity dump tools):
    <root>/reports/dll_monoscript_map.json      (DumpDllScripts.Run, pre-fix project)
    <root>/reports/package_monoscript_map.json  (DumpPackageScripts.Run, fixed project)

Effects:
    * restores original scenes / prefabs / URP assets from the pre-fix backup,
    * rewrites every `m_Script: {fileID: <dllFileId>, guid: <dllGuid>, type: 3}` whose (guid, fileId)
      belongs to Unity.RenderPipelines.Core.Runtime / Unity.RenderPipelines.Universal.Runtime into
      `m_Script: {fileID: 11500000, guid: <packageScriptGuid>, type: 3}`,
    * writes <root>/reports/script_remap.json (applied mapping + unmatched classes).

Only run this AFTER the player-built URP DLLs were replaced by the official URP package,
and BEFORE deleting anything else, so the original serialized component data survives.
"""
import argparse
import json
import os
import re
import shutil

TARGET_ASSEMBLIES = {"Unity.RenderPipelines.Core.Runtime", "Unity.RenderPipelines.Universal.Runtime"}
SCRIPT_RE = re.compile("m_Script: [{]fileID: (-?[0-9]+), guid: ([0-9a-f]{32}), type: 3[}]")
RESTORE_DIRS = ["Assets/Scenes", "Assets/MonoBehaviour", "Assets/GameObject", "Assets/Resources"]


def build_maps(root):
    dll_entries = json.load(open(os.path.join(root, "reports", "dll_monoscript_map.json"), encoding="utf-8"))["entries"]
    dllmap = {}
    for e in dll_entries:
        if e["assembly"] in TARGET_ASSEMBLIES:
            dllmap[(e["guid"], int(e["fileId"]))] = e["class"]

    pkgmap = {}
    pkg_entries = json.load(open(os.path.join(root, "reports", "package_monoscript_map.json"), encoding="utf-8"))["entries"]
    for e in pkg_entries:
        pkgmap.setdefault(e["class"], e["guid"])
    return dllmap, pkgmap


def restore_originals(cur, bak):
    restored = 0
    for rd in RESTORE_DIRS:
        src = os.path.join(bak, rd)
        if not os.path.isdir(src):
            continue
        for dirpath, _dirs, files in os.walk(src):
            for f in files:
                s = os.path.join(dirpath, f)
                rel = os.path.relpath(s, bak).replace("\\", "/")
                d = os.path.join(cur, rel)
                os.makedirs(os.path.dirname(d), exist_ok=True)
                shutil.copy2(s, d)
                restored += 1
    gs_src = os.path.join(bak, "ProjectSettings", "GraphicsSettings.asset")
    if os.path.exists(gs_src):
        os.makedirs(os.path.join(cur, "ProjectSettings"), exist_ok=True)
        shutil.copy2(gs_src, os.path.join(cur, "ProjectSettings", "GraphicsSettings.asset"))
    return restored


def patch_all(cur, remap):
    changed_files = 0
    replaced = 0
    exts = (".unity", ".prefab", ".asset", ".mat", ".controller")
    for dirpath, _dirs, files in os.walk(os.path.join(cur, "Assets")):
        for f in files:
            if not f.endswith(exts):
                continue
            p = os.path.join(dirpath, f)
            try:
                text = open(p, encoding="utf-8", errors="ignore").read()
            except OSError:
                continue
            if "m_Script:" not in text:
                continue
            count = [0]

            def sub(m):
                key = (m.group(2), int(m.group(1)))
                new_guid = remap.get(key)
                if new_guid is None:
                    return m.group(0)
                count[0] += 1
                return "m_Script: {fileID: 11500000, guid: %s, type: 3}" % new_guid

            new_text = SCRIPT_RE.sub(sub, text)
            if count[0]:
                open(p, "w", encoding="utf-8", newline="").write(new_text)
                changed_files += 1
                replaced += count[0]
    return changed_files, replaced


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", required=True, help="recovery root containing reports/")
    ap.add_argument("--cur", required=True, help="recovered (fixed) project directory")
    ap.add_argument("--bak", required=True, help="pre-fix project backup directory")
    args = ap.parse_args()

    dllmap, pkgmap = build_maps(args.root)
    print("dll refs:", len(dllmap), "package types:", len(pkgmap))

    remap = {}
    unmatched = {}
    for key, cls in dllmap.items():
        guid = pkgmap.get(cls)
        if guid:
            remap[key] = guid
        else:
            unmatched["%s|%d" % key] = cls
    print("remapped:", len(remap), "unmatched:", len(unmatched))
    for k, v in list(unmatched.items())[:25]:
        print("   unmatched:", k, v)

    os.makedirs(os.path.join(args.root, "reports"), exist_ok=True)
    json.dump({"remap": {"%s|%d" % k: v for k, v in remap.items()}, "unmatched": unmatched},
              open(os.path.join(args.root, "reports", "script_remap.json"), "w"), indent=1)

    print("restored original files:", restore_originals(args.cur, args.bak))
    changed, replaced = patch_all(args.cur, remap)
    print("patched files:", changed, "script refs replaced:", replaced)


if __name__ == "__main__":
    main()
