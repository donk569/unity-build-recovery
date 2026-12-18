# Script remap and shader repair

Both repairs are automated; both must be applied **after** replacing player-built package DLLs with official packages.

## A. MonoScript reference remap (fixes Missing Scripts)

### Why

A recovered scene references package components as
`m_Script: {fileID: <dll-internal id>, guid: <dll guid>, type: 3}`.
Once the player-built DLL is removed and the official package is installed, that reference resolves to nothing.
Deleting the component and adding a fresh one loses the original serialized fields
(light colour/intensity, shadow flags, volume settings, renderer index…).

### Steps

1. **Dump the DLL map** from the *pre-fix* project (which still contains the player-built DLLs):
   copy `scripts/unity/DumpDllScripts.cs` into its `Assets/Editor/`, run
   `Unity.exe -batchmode -quit -projectPath <pre-fix project> -executeMethod DumpDllScripts.Run`
   → `dll_monoscript_map.json` with `{"dll","guid","fileId","class","assembly"}` entries.
2. **Dump the package map** from the fixed project:
   `DumpPackageScripts.Run` → `package_monoscript_map.json` with `{"path","guid","fileId","class","assembly"}`
   for every `Packages/com.unity.render-pipelines.*/**.cs`.
3. **Rewrite references** with `scripts/remap_scripts.py`:
   - restores original scenes/prefabs/URP assets from the pre-fix backup,
   - replaces every `m_Script: {fileID: <old>, guid: <dllGuid>, type: 3}` whose `(guid, fileId)` belongs to
     `Unity.RenderPipelines.Core.Runtime` / `Unity.RenderPipelines.Universal.Runtime` with
     `m_Script: {fileID: 11500000, guid: <packageScriptGuid>, type: 3}`,
   - writes `script_remap.json` (applied mapping + unmatched classes).
4. Re-validate; unmatched classes (generic or editor-only types) stay as Missing Scripts — report them.

### Result in the reference run

101 references remapped across 35 files; scenes and prefabs ended with **0 Missing Scripts**, and original
component data (e.g. Global Light 2D `m_Color=(0.62,0.72,1)`, `m_Intensity=1.35`, `m_ShadowIntensityEnabled=0`)
was preserved.

## B. Shader repair (fixes black sprites / stripes)

### Why

AssetRipper exports shaders by decompiling the build. URP shaders exported this way are incomplete
(e.g. `Universal Render Pipeline/2D/Sprite-Unlit-Default` ends up with a single pass), so any material or
renderer asset that references them renders black silhouettes or colour garbage.

### Steps (`scripts/unity/ShaderRepair.cs`)

1. Build a map `shaderName → package Shader` from `Packages/com.unity.render-pipelines.*/**.shader`.
2. For every material whose shader asset lives under `Assets/Shader/` and whose name exists in the map,
   assign the package shader.
3. For every `.asset` (ScriptableObject: `Renderer2D.asset`, `UniversalRP.asset`, `PostProcessData.asset`, …)
   iterate `SerializedObject` properties and replace `Shader` references the same way.
4. Delete exported shader assets whose name duplicates a package shader (prevents `Shader.Find` picking the broken one).
5. `AssetDatabase.SaveAssets()` + `Refresh()`; write a repair log.

### Result in the reference run

3 materials + 30 ScriptableObject references repointed, 33 duplicate exported shaders deleted
(`Assets/Shader` went from 42 to 9 files); background layers, player, enemies and coins rendered correctly and
matched the original build.

## Order matters

```
replace player-built DLLs  →  remap m_Script refs  →  repair shaders  →  validate  →  screenshots
```

Remapping before shader repair keeps original component data; shader repair last avoids re-breaking materials.
