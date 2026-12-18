# Driving a live Unity Editor over MCP

Useful when batchmode screenshots are not trustworthy or when the user wants to see the game running.

## Bridge

- Package `com.coplaydev.unity-mcp`; server listens on `http://127.0.0.1:8080/mcp` (streamable HTTP JSON-RPC).
- Handshake: `POST /mcp` with `initialize` → keep the `Mcp-Session-Id` response header → send
  `notifications/initialized` → then `tools/list`, `resources/read`, `tools/call`.
- Responses arrive as SSE (`event: message` / `data: {...}`); a single POST may contain several events.

## Multiple instances

`resources/read` on `mcpforunity://instances` lists `Name@hash` for every connected Editor.
Call `tools/call set_active_instance {"instance":"Name@hash"}` before any other tool, otherwise calls fail with
"Multiple Unity instances are connected".

## Useful tools

| Tool | Typical arguments |
|---|---|
| `set_active_instance` | `{"instance":"Project@hash"}` |
| `manage_scene` | `{"action":"load","path":"Assets/Scenes/MainMenu.unity"}` |
| `manage_editor` | `{"action":"play"}` / `{"action":"stop"}` |
| `execute_code` | `{"action":"execute","code":"<C# method body>","safety_checks":false}` |
| `read_console` | `{"action":"get","count":50}` |
| `refresh_unity` | asset refresh / recompile |

Resources: `mcpforunity://project/info`, `mcpforunity://editor/state`, `mcpforunity://instances`.

## Getting a trustworthy screenshot

`ScreenCapture.CaptureScreenshot("<abs path>.png")` captures the Game view **including IMGUI** but:

- it can return a **stale frame** when the Editor window is occluded/unfocused — bring the window to the front first;
- it does not include world rendering if the Game view is not repainting.

Reliable alternative for the world only: assign a `RenderTexture` to `Camera.main.targetTexture`, wait a few frames,
read pixels back, restore `targetTexture = null` (`Camera.Render()` alone produces a blank image under URP).

## Bootstrapping the bridge in a recovered project

1. Add the package to `Packages/manifest.json`.
2. Remove a player-built `MCPForUnity.Runtime.dll` from `Assets/Plugins` (duplicate assembly name).
3. Copy `scripts/unity/McpBootstrap.cs` into `Assets/Editor/` and launch with
   `Unity.exe -projectPath <proj> -executeMethod McpBootstrap.Enable` (no `-batchmode`).

## Pitfalls

- Entering Play Mode triggers a **domain reload**: editor-side state must live in `SessionState`.
- Splash/cover overlays (e.g. a runtime splash that creates its own Canvas) can hide the world in screenshots —
  destroy the overlay objects before capturing, but remember they are part of the game.
- `Time.timeScale` may be changed by game logic (slow-motion on death); set it explicitly when capturing.
