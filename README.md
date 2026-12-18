# unity-build-recovery

An agent skill for recovering an **editable, runnable Unity Editor project** from a shipped Windows build
(`Game.exe` + `Game_Data/`), including the repairs that make the recovered project actually render.

![before / after / original](assets/comparison/comparison_before_after_original.png)

| Broken export (player-built URP DLLs + decompiled shaders) | After the three-layer repair | Original build |
|---|---|---|
| ![before](assets/comparison/before_black_world_and_stripes.png) | ![after](assets/comparison/after_fixed_level_start.png) | ![original](assets/comparison/original_game_level.png) |

## What the skill covers

1. Tool research and selection (AssetRipper, ILSpy/ilspycmd, Il2CppDumper/Cpp2IL, Unity batchmode, MCP for Unity).
2. Build analysis: Unity version, Mono vs IL2CPP, CPU arch, render pipeline, scenes, plugins, Addressables.
3. Asset recovery and C# decompilation.
4. Project reconstruction (scene names, build settings, packages).
5. **Three-layer rendering repair** — the part most guides skip:
   - replace player-built URP runtime DLLs with official packages,
   - remap `m_Script` references from DLL-internal MonoScript IDs to package scripts (preserving serialized data),
   - replace AssetRipper's incomplete decompiled URP shaders with package shaders.
6. Verification with batchmode JSON, Play Mode smoke tests, and screenshots compared against the original build.

## Repository layout

```
unity-build-recovery/
├── SKILL.md                      # skill entry point (frontmatter + workflow)
├── references/                   # tools, workflow, AssetRipper API, MCP, troubleshooting, repairs, verification
├── scripts/
│   ├── remap_scripts.py          # rewrite m_Script references (plugin DLL -> package script)
│   ├── mcp_client.py             # minimal MCP-for-Unity HTTP client
│   ├── gui_helpers.py            # play/screenshot helpers on top of the client
│   └── unity/                    # editor C# tools (validator, shader repair, dumpers, MCP bootstrap)
└── assets/comparison/            # before / after / original screenshots
```

## Quick start

1. Copy the folder into your skills directory (for WorkBuddy: `~/.workbuddy/skills/unity-build-recovery/`).
2. Ask the agent to recover a Unity build; it will follow `SKILL.md`.
3. Before using the bundled C# tools, edit the absolute paths at the top of each file and copy them into
   `<recovered project>/Assets/Editor/`.

## Requirements

- Windows, Git Bash, Python 3.10+ (plus `pillow`, `mss` for image work)
- .NET SDK (for `ilspycmd`)
- The exact Unity Editor version of the target build
- Optional: MCP for Unity package for live GUI control

## Legal

Only recover builds you own or are permitted to analyse. Recovered assets and code remain the property of
their authors; do not redistribute them.
