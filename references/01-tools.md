# Tools

All tools are free/open source. Verified on Windows 10/11 with Git Bash, Python 3.13, .NET SDK 10, Unity 2022.3.x.

## AssetRipper (asset + project export)

- Repo: `AssetRipper/AssetRipper`, GPL-3.0, actively maintained (9k+ stars at time of writing).
- Download: `https://github.com/AssetRipper/AssetRipper/releases/latest/download/AssetRipper_win_x64.zip`
  (portable; contains `AssetRipper.GUI.Free.exe` + `capstone.dll`).
- Supports Unity 3.5 → 6000.x; handles Mono and IL2CPP builds.
- CLI: `--headless [--port N] [--log-path P] [--log] [--version] [--help]`.
  `--headless` starts a local web server; drive it over HTTP (see `03-assetripper-api.md`).
- Exports: Unity project (`Assets/Packages/ProjectSettings`), raw primary content, decompiled scripts.
- Known limitation: `BuildSettings` in `globalgamemanagers` can fail to parse
  (`ArgumentOutOfRangeException` in `ReadRelease_ArrayAlign_Int32`) → exported `EditorBuildSettings.asset` is empty
  and must be written manually.

## ILSpy / ilspycmd (C# decompile)

- Repo: `icsharpcode/ILSpy`, MIT.
- Install: `dotnet tool install -g ilspycmd` (binary lands in `%USERPROFILE%\.dotnet\tools\.store\...\ilspycmd.exe`;
  Git Bash cannot exec the `.cmd` shim — call the `.exe` directly).
- Usage: `ilspycmd -l c Assembly-CSharp.dll` (list types), `ilspycmd -p -o <dir> Assembly-CSharp.dll` (project decompile).
- Mono builds decompile completely (method bodies, fields, coroutines, closures). No stub bodies involved.

## IL2CPP route (only when `GameAssembly.dll` + `global-metadata.dat` exist)

- **Il2CppDumper** (`Perfare/Il2CppDumper`, MIT, v6.7.46): dumps `dump.cs`, `script.json`, `DummyDll/`.
- **Cpp2IL** (`SamboyCoding/Cpp2IL`, MIT): `--game-path=<dir>`, outputs pseudo assemblies / ISIL.
- Read the resulting dummy DLLs with ILSpy. Method bodies are **not** recoverable; report that explicitly.

## Unity Editor (batchmode + GUI)

- Use the **exact** editor version of the build (check `UnityPlayer.dll` `ProductVersion`, e.g. `2022.3.62f3c1`).
- Batch: `Unity.exe -batchmode -quit -projectPath <proj> -executeMethod <Class>.<Method> -logFile <log>`.
- Play-mode automation must survive **domain reload**: store state in `SessionState` and re-hook with
  `[InitializeOnLoad]`; static fields and event subscriptions are wiped when entering Play Mode.
- `Camera.Render()` into a `RenderTexture` returns a blank image under URP — do not use it as evidence.
  Use `ScreenCapture.CaptureScreenshot` (Game view) or assign `camera.targetTexture` and read it back after a few frames.

## MCP for Unity (optional, live GUI control)

- Package: `com.coplaydev.unity-mcp` (git URL `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main`).
- Bridge: `http://127.0.0.1:8080/mcp` (streamable HTTP JSON-RPC). See `04-mcp-unity.md`.
- Adding the package to a recovered project collides with a player-built `MCPForUnity.Runtime.dll` in
  `Assets/Plugins` (duplicate assembly) — move that DLL out first.

## Tools evaluated and rejected

| Tool | Why not |
|---|---|
| Game Spelunker | Unity **6000.3+** Editor package; not an agent skill; unusable on 2022.3 projects |
| Unity-UnBuilder | 1 star, unmaintained, WIP research project |
| AssetStudio | archived (2022), no project rebuild, no script decompile |
| UABEA | bundle editing only; unnecessary when there are no AssetBundles |

## Auxiliary Python packages

- `pillow` — crop/upscale screenshots, build comparison composites.
- `mss` — desktop screenshots (useful to prove what the user actually sees).
