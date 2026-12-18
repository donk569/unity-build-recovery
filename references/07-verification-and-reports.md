# Verification and reports

## Checklist (all items need evidence)

| # | Check | Evidence |
|---|---|---|
| 1 | Project opens | batchmode import exit code 0, Unity log |
| 2 | Scripts compile | `0 error CS` in log |
| 3 | Scenes open | `validation_static.json → scenes[].opened` |
| 4 | Prefabs intact | `prefabWithMissingScripts == 0` |
| 5 | Materials | `materialBrokenShader == 0`; note error-shader editor materials |
| 6 | Textures / sprites / audio / fonts load | counts + `*Broken == 0` |
| 7 | Missing references | `missingScripts == 0`, `brokenObjectRefs == 0`, `missingPrefabInstances == 0` |
| 8 | Render pipeline | `renderPipeline` is the expected URP/HDRP asset |
| 9 | Play Mode | `validation_play.json`: `enteredPlayMode`, `errorCount/exceptionCount/assertCount == 0` |
| 10 | Visuals | screenshots that were actually inspected, compared with the original build |

## Validator (`scripts/unity/RecoveryValidator.cs`)

- `RecoveryValidation.RecoveryValidator.RunStatic` — pipeline, colour space, asset type counts, per-scene
  GameObject/component/missing-script/broken-reference counts, prefab/material/texture/sprite/audio/font/shader checks.
- `RecoveryValidation.RecoveryValidator.RunPlay` — enters Play Mode for each build scene, records errors/exceptions/asserts,
  attempts a screenshot, writes `validation_play.json`. State lives in `SessionState` + `[InitializeOnLoad]` so it
  survives domain reload.
- Both write JSON and exit with code `0` (clean) or `2` (issues recorded).

## Report templates

### BUILD_ANALYSIS.md

- File inventory with sizes (EXE, `UnityPlayer.dll`, `*_Data`, `Managed`, plugins, serialized files, `StreamingAssets`).
- Unity version (with evidence), Mono vs IL2CPP (evidence), CPU arch (PE machine), render pipeline,
  colour space, input handler, scene list with original paths, asset counts, third-party plugin versions,
  Addressables/AssetBundle presence, build GUID, company/product name.
- Build health: encryption/obfuscation, readable assemblies, known AssetRipper read errors.

### RECOVERY_REPORT.md

- Deliverables and paths.
- Classification table: recovered / partially recovered / unrecoverable / manually rebuilt.
- Code recovery summary: type counts, line counts, decompiler used, statement that method bodies are real (Mono)
  or signatures only (IL2CPP).
- Every manual change with reason (scene renames, build settings, package manifest, plugin DLL removals,
  script remap, shader repair, added editor tools).
- Problem log: symptom → root cause → fix → evidence.
- Verification table (the checklist above) + explicit list of what is **not** verified.
- Follow-up recommendations.

### TOOLS_REPORT.md

Per tool: repo, stars, last commit, licence, Windows support, Unity version range, Mono/IL2CPP support,
whether an agent skill exists, local install/verification result, and why it was accepted or rejected.

## Honesty rules

- Never report a blank/black screenshot as "rendering verified".
- State when screenshots required disabling gameplay systems (fall detector, player freeze) to observe the scene.
- List residual warnings and editor-only defects separately from gameplay defects.
