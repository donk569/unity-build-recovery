# Workflow

## Phase 0 — Backup and workspace

```bash
mkdir -p recovery/{tools,reports,backup,Recovered_Assets,Recovered_Code,Recovered_Unity_Project}
cp -r "<original build dir>" recovery/backup/<Name>_Original     # original stays read-only
```

## Phase 1 — Tool research

Produce `reports/TOOLS_REPORT.md`: for each candidate tool record stars, last commit, licence, Windows support,
Unity version range, Mono/IL2CPP support, whether a real agent skill exists. Install only what the build needs.

## Phase 2 — Build analysis (before any extraction)

```bash
# Unity version
powershell -NoProfile -Command "(Get-Item 'UnityPlayer.dll').VersionInfo | Format-List ProductVersion"
# strings in globalgamemanagers: version + build scene paths
python - <<'EOF'
import re
d=open('Game_Data/globalgamemanagers','rb').read()
print([s.decode('latin1') for s in re.findall(rb'[\x20-\x7e]{5,}', d)][:200])
EOF
ls Game_Data/Managed | wc -l        # >0 and no GameAssembly.dll  -> Mono
ls Game_Data/il2cpp_data 2>/dev/null # exists -> IL2CPP
```

Record: Unity version, Mono/IL2CPP, CPU arch (PE machine `0x8664`), render pipeline (URP/HDRP/Built-in),
scene count + original scene paths, asset counts, third-party plugin DLL versions, Addressables/bundle usage.
Write `reports/BUILD_ANALYSIS.md`. Do not extract before this is done.

## Phase 3 — Asset recovery

```bash
cd recovery/tools/assetripper && unzip -q AssetRipper_win_x64.zip
./AssetRipper.GUI.Free.exe --headless --port 51234 --log-path "$PWD/ar.log" &   # background task
curl -s http://127.0.0.1:51234/openapi.json -o openapi.json                     # discover endpoints
curl -s -X POST http://127.0.0.1:51234/LoadFolder       --data-urlencode "path=<backup dir>"
curl -s -X POST http://127.0.0.1:51234/Export/UnityProject   --data-urlencode "path=<Recovered_Unity_Project>"
curl -s -X POST http://127.0.0.1:51234/Export/PrimaryContent --data-urlencode "path=<Recovered_Assets>"
```

## Phase 4 — Code recovery

```bash
ILSPY="$USERPROFILE/.dotnet/tools/.store/ilspycmd/<ver>/ilspycmd.win-x64/<ver>/tools/any/win-x64/ilspycmd.exe"
"$ILSPY" -p -o recovery/Recovered_Code/Assembly-CSharp "<backup>/Game_Data/Managed/Assembly-CSharp.dll"
```

## Phase 5 — Project reconstruction (manual, minimal, documented)

1. `ProjectSettings/ProjectVersion.txt` → exact editor version of the build.
2. Rename `level0/level1/...` back to the original scene names taken from `globalgamemanagers`
   (keep `.meta` and GUIDs; game code usually checks `Application.CanStreamedLevelBeLoaded("Level_01")`).
3. Write `ProjectSettings/EditorBuildSettings.asset` with the scenes in original order.
4. Add UPM packages that match the plugin DLL versions found in `Managed/`.

## Phase 6 — Rendering repair

Apply the three layers from `SKILL.md` (pipeline → script remap → shaders). See
`references/06-remap-and-shader-repair.md`. Verify each layer with a screenshot before moving on.

## Phase 7 — Verification and report

Run `RecoveryValidator.RunStatic` and `RunPlay` in batchmode, capture GUI screenshots, compare with the original
executable, then write `reports/RECOVERY_REPORT.md` (see `references/07-verification-and-reports.md`).
