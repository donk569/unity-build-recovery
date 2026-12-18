# Troubleshooting

## Symptom → cause → fix

| Symptom | Root cause | Fix |
|---|---|---|
| Whole world black in Editor Play, HUD visible; even a newly created diagnostic sprite is invisible | Player-built URP runtime DLLs in `Assets/Plugins` do not render in the Editor | Add official `com.unity.render-pipelines.universal`, delete the player-built URP DLLs |
| Hundreds of Missing Scripts right after switching to the official package | `m_Script` references use DLL-internal MonoScript fileIDs/GUIDs | Remap references (`06-remap-and-shader-repair.md`); do **not** just delete and re-add components — that loses serialized data |
| Background layers render as black silhouettes, sprites have black boxes, colour stripes | AssetRipper's decompiled URP shader assets are incomplete (2D sprite shader has 1 pass) | Repoint materials + renderer assets to package shaders, delete duplicate exported shaders (`ShaderRepair.cs`) |
| `Play Mode` crashes with `SIGSEGV` in `BurstCompilerService::CompileAsyncDelegateMethod` | Player-built `Unity.Burst/Collections/2D.Animation` DLLs run `$BurstDirectCallInitializer` against the Editor's Burst backend | Replace those DLLs with official packages (2d.animation, 2d.spriteshape, burst, collections, mathematics) |
| Exported `EditorBuildSettings.asset` has `m_Scenes: []` | AssetRipper failed to parse `BuildSettings` | Write the scene list manually (original order and names) |
| Scene loads but `SceneManager.LoadScene("Level_01")` fails | Scene files are named `level0/level1/...` | Rename to original scene names from `globalgamemanagers`, keep `.meta`/GUID |
| Screenshots are blank white (~12 KB) | `Camera.Render()` into a RenderTexture does not work under URP | Use Game view `ScreenCapture` or `camera.targetTexture` + readback after frames |
| Screenshots show an old frame (e.g. splash logo) although objects were destroyed | Game view not repainting because the Editor window is occluded | Bring the window to the front, then capture |
| Black screen with a logo in the middle | Runtime splash overlay (`JcgameSplash` pattern) creates its own Canvas and can be orphaned if destroyed mid-fade | Let it finish, or destroy its Canvas/Logo objects too |
| Fail screen ("掉落屋顶"/"生命归零") appears in every capture | No player input — game logic is working | Freeze the player / disable the fall detector only for observation, and say so in the report |
| `SendMessage cannot be called during Awake… OnSpriteTilingPropertyChange` spam | Sprite tiling callbacks during scene init | Warning only; not an error |

## Diagnostic techniques that actually worked

1. **Sprite-group elimination with a pixel probe** — hide one group of `SpriteRenderer`s at a time, capture,
   and count near-black sample pixels. This identified the background layers as the black-band source.
2. **GPU texture readback** — `Graphics.Blit(texture, rt)` + `ReadPixels` and compute mean RGB/alpha.
   Proved the exported textures were correct and the problem was in the shader/material layer.
3. **Material swap** — temporarily assign `new Material(Shader.Find("Sprites/Default"))` to a suspect renderer;
   if the artifact disappears, the original material/shader is at fault.
4. **Shader inspection** — `material.shader` asset path under `Assets/Shader/` plus `shader.passCount`
   (1 pass for a URP 2D sprite shader is a red flag).
5. **Property/asset diffing** — `SerializedObject` iteration against a freshly created default instance
   to see which fields of a restored asset differ from package defaults.
6. **Original-build comparison** — run the shipped EXE, capture it, and compare with the recovered project.
   This is the only trustworthy acceptance test for "does it look right".

## Things that are *not* bugs

- Black triangles at the corners of an IMGUI card (dark backdrop + rounded rect) — verify against the original build.
- ProBuilder HDRP/LWRP editor materials resolving to `Hidden/InternalErrorShader` in a URP-only project.
