# AssetRipper headless HTTP API

Start: `AssetRipper.GUI.Free.exe --headless --port 51234 --log-path <log>`
(without `--headless` it opens a browser UI; with `--port 0` it picks a random port).

## Discovery

- `GET /openapi.json` — full schema (paths + `components.schemas`).
- `GET /swagger` — human UI.
- `GET /` — home page (shows loaded state).

## Core endpoints (all `application/x-www-form-urlencoded`)

| Method | Path | Body | Purpose |
|---|---|---|---|
| POST | `/LoadFolder` | `path=<game dir>` | load a build folder (EXE + `*_Data`) |
| POST | `/LoadFile` | `path=<file>` | load a single serialized file / bundle |
| POST | `/Export/UnityProject` | `path=<out dir>` | export editable project |
| POST | `/Export/PrimaryContent` | `path=<out dir>` | export raw assets + assemblies + decompiled scripts |
| POST | `/Reset` | – | clear loaded data |
| GET | `/Settings/Edit` | – | settings form (field names below) |
| POST | `/Settings/Update` | form fields | change settings |
| GET | `/Collections/Count`, `/Scenes/View`, `/FailedFiles/View` | `path=` required | inspection |

Responses are `302` redirects on success; read the log file for progress and errors.

## Settings field names (from `/Settings/Edit`)

`ScriptContentLevel`, `ScriptExportMode`, `ScriptLanguageVersion`, `ScriptTypesFullyQualified`,
`ShaderExportMode`, `SpriteExportMode`, `ImageExportFormat`, `TextureExportFormat`,
`AudioExportFormat`, `TextExportFormat`, `LightmapTextureExportFormat`,
`EnablePrefabOutlining`, `EnableStaticMeshSeparation`, `EnableAssetDeduplication`,
`ExportUnreadableAssets`, `IgnoreStreamingAssets`, `BundledAssetsExportMode`,
`PreferOriginalTextureExtension`, `PublicizeAssemblies`, `RemoveNullableAttributes`,
`SaveSettingsToDisk`, `DefaultVersion`, `TargetVersion`.

## Reading the log

The log lists found game files, the scripting backend (`Files use the 'Mono' scripting backend`),
assembly count, per-object export progress, and errors such as:

```
Import [Error] : Error during reading of asset type BuildSettings ... ArgumentOutOfRangeException
```

That specific error means the exported `EditorBuildSettings.asset` has an empty scene list — write it manually.

## Output layout

`Export/UnityProject` writes `<out>/ExportedProject/{Assets,Packages,ProjectSettings}` plus
`<out>/AuxiliaryFiles/{GameAssemblies,path_id_map.json}` (build DLL copies and a path→PathID map).
