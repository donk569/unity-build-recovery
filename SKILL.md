---
name: unity-build-recovery
description: This skill should be used when a Windows Unity game build (EXE + *_Data folder) must be reverse engineered back into an editable Unity Editor project — covering tool selection (AssetRipper / ILSpy / Unity batchmode / MCP for Unity), build analysis (Unity version, Mono vs IL2CPP, URP, scenes, plugins), asset and C# recovery, project reconstruction, and the three-layer rendering repair (player-built URP DLL replacement, MonoScript reference remapping, decompiled-shader replacement) plus verification with real screenshots. Trigger phrases include "Unity 逆向", "恢复 Unity 工程", "解包 Unity 游戏", "AssetRipper", "GameAssembly", "IL2CPP 还原", "工程恢复", "unity build to project".
agent_created: true
---

# Unity Build → Editable Project Recovery

Recover an editable, runnable Unity Editor project from a shipped Windows build (`Game.exe` + `Game_Data/`).
This skill encodes a workflow that was executed end to end on a real build (Unity 2022.3.62f3c1, Mono, URP 2D) and
contains the non-obvious repairs that make the recovered project actually **render** instead of showing a black world.

## Hard rules

1. **Never modify the original build.** Copy it first; every tool reads the copy.
2. **Never import recovered content into another existing project.** Build the recovered project in its own directory.
3. **Identify the build before extracting** (version, Mono/IL2CPP, pipeline). Mono and IL2CPP need different code routes.
4. **Never fabricate results.** Mark every item as recovered / partially recovered / unrecoverable / manually rebuilt.
5. **Verify with real evidence**: batchmode validation JSON, Unity logs, and screenshots that are actually inspected.
   A blank or black screenshot is a defect to diagnose, not an acceptable result.
6. Free tools only; do not call paid APIs or AssetRipper Premium.

## Toolchain (details in `references/01-tools.md`)

| Purpose | Tool | Notes |
|---|---|---|
| Asset + project export | **AssetRipper Free 2.x** (win_x64 zip) | Run `--headless --port <p>`, drive its HTTP API with curl |
| C# decompile (Mono) | **ilspycmd** (`dotnet tool install -g ilspycmd`) | `-p -o <dir> Assembly-CSharp.dll` |
| IL2CPP (only if needed) | **Il2CppDumper** / **Cpp2IL** | Not used for Mono builds |
| Editor automation | **Unity Editor batchmode** `-executeMethod` | Use the exact editor version of the build |
| Live GUI control | **MCP for Unity** HTTP bridge (`http://127.0.0.1:8080/mcp`) | Optional but required for trustworthy screenshots |
| Editor C# helpers | `scripts/unity/*.cs` | Validator, shader repair, script remap dumpers, MCP bootstrap |

## Workflow (details in `references/02-workflow.md`)

1. **Research tools** — confirm versions, licences, Windows support; write `TOOLS_REPORT.md`.
2. **Analyze the build** — PE machine, `UnityPlayer.dll` version, `globalgamemanagers` version + scene paths,
   `Managed/` vs `GameAssembly.dll`, plugin DLL versions, Addressables/bundle presence. Write `BUILD_ANALYSIS.md`.
3. **Recover assets** — AssetRipper `POST /LoadFolder` → `POST /Export/UnityProject` and `POST /Export/PrimaryContent`.
4. **Recover code** — Mono: ilspycmd project decompile. IL2CPP: Il2CppDumper/Cpp2IL + ILSpy on dummy DLLs.
5. **Rebuild the project** — restore scene names from build settings, fill `EditorBuildSettings.asset`,
   align `ProjectVersion.txt`, add UPM packages.
6. **Apply the three-layer rendering repair** (see below) — this is what separates a broken export from a working one.
7. **Verify** — static validation, Play Mode smoke test, real screenshots, compare with the original build.

## The three-layer rendering repair (critical)

An AssetRipper export of a URP game renders **black** in the Editor until all three layers are fixed.
Full diagnosis and exact commands are in `references/05-troubleshooting.md` and `references/06-remap-and-shader-repair.md`.

| Layer | Symptom | Cause | Fix |
|---|---|---|---|
| 1. Pipeline | Whole world black, even a freshly created diagnostic sprite | Player-built URP runtime DLLs placed in `Assets/Plugins` do not render in the Editor | Add official `com.unity.render-pipelines.universal`, delete the player-built URP DLLs |
| 2. Script refs | Hundreds of Missing Scripts after layer 1 | `m_Script` refs point at DLL-internal MonoScript fileIDs/GUIDs | Dump DLL fileID→class map, dump package class→GUID map, rewrite `m_Script` refs (`scripts/remap_scripts.py`) |
| 3. Shaders | Black silhouettes / black boxes around sprites / colour stripes | AssetRipper's decompiled URP shader assets are incomplete (2D sprite shader has 1 pass) | Repoint materials and renderer assets to package shaders, delete duplicate exported shaders (`scripts/unity/ShaderRepair.cs`) |

Apply layer 2 **before** deleting anything else: it restores the original serialized component data
(light colours, intensities, shadow flags) that a default re-added component would lose.

## Bundled resources

- `references/01-tools.md` — tool matrix, install commands, version compatibility, licence notes.
- `references/02-workflow.md` — phase-by-phase commands and decision points.
- `references/03-assetripper-api.md` — headless HTTP API cheat sheet (endpoints, form fields, settings).
- `references/04-mcp-unity.md` — driving a live Editor over MCP (instance selection, play, screenshots, pitfalls).
- `references/05-troubleshooting.md` — symptom → root cause → fix table, including stale-screenshot traps.
- `references/06-remap-and-shader-repair.md` — the two automated repairs in detail.
- `references/07-verification-and-reports.md` — validation checklist and report templates.
- `scripts/remap_scripts.py` — rewrite `m_Script` references from plugin DLLs to package scripts.
- `scripts/mcp_client.py`, `scripts/gui_helpers.py` — minimal MCP HTTP client and play/screenshot helpers.
- `scripts/unity/*.cs` — `RecoveryValidator`, `ShaderRepair`, `RecoveryRepair`, `DumpDllScripts`, `DumpPackageScripts`, `McpBootstrap`.
- `assets/comparison/` — before/after/original screenshots from the reference recovery (see its README).

## Editing the bundled C# tools

The scripts under `scripts/unity/` contain absolute paths from the reference run
(`D:/unity/dashres/recovery/...`, report output paths). Update those constants before use.
Copy them into `<recovered project>/Assets/Editor/` and run with
`Unity.exe -batchmode -quit -projectPath <project> -executeMethod <Class>.<Method> -logFile <log>`.

## Expected deliverables

`TOOLS_REPORT.md`, `BUILD_ANALYSIS.md`, `RECOVERY_REPORT.md`, recovered project, raw asset dump,
decompiled code, validation JSON, screenshots, and a backup of the original build.
