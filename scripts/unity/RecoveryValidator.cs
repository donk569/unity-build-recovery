// RecoveryValidator.cs
// 人工新增的工程验证脚本（非原游戏内容）。
// 用途：在 Unity batchmode 下对恢复工程做静态资产检查与 Play Mode 冒烟测试。
// 用法：
//   Unity.exe -batchmode -projectPath <proj> -executeMethod RecoveryValidation.RecoveryValidator.RunStatic -logFile <log>
//   Unity.exe -batchmode -projectPath <proj> -executeMethod RecoveryValidation.RecoveryValidator.RunPlay   -logFile <log>

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecoveryValidation
{
    [Serializable]
    public class StatItem
    {
        public string name;
        public int count;
    }

    [Serializable]
    public class SceneReport
    {
        public string path;
        public string sceneName;
        public bool opened;
        public int rootObjects;
        public int gameObjects;
        public int components;
        public int missingScripts;
        public int missingPrefabInstances;
        public int brokenObjectRefs;
        public int customMonoBehaviours;
        public int uiMonoBehaviours;
        public int spriteRenderers;
        public int meshRenderers;
        public int meshFilters;
        public int cameras;
        public int canvases;
        public int audioSources;
        public int animators;
        public int particleSystems;
        public int rigidbodies2D;
        public int colliders2D;
        public List<StatItem> topScripts = new List<StatItem>();
        public List<StatItem> brokenRefExamples = new List<StatItem>();
        public List<StatItem> missingScriptExamples = new List<StatItem>();
    }

    [Serializable]
    public class StaticReport
    {
        public string unityVersion;
        public string renderPipeline;
        public string qualityRenderPipeline;
        public string colorSpace;
        public string activeInputHandler;
        public int totalAssets;
        public List<StatItem> assetTypeCounts = new List<StatItem>();
        public List<string> buildScenes = new List<string>();
        public List<SceneReport> scenes = new List<SceneReport>();
        public int prefabTotal;
        public int prefabWithMissingScripts;
        public int prefabMissingScripts;
        public int materialTotal;
        public int materialBrokenShader;
        public int materialErrorShader;
        public List<StatItem> materialShaderUsage = new List<StatItem>();
        public int textureTotal;
        public int textureBroken;
        public int spriteTotal;
        public int spriteBroken;
        public int audioTotal;
        public int audioBroken;
        public int fontTotal;
        public int fontBroken;
        public int animatorControllerTotal;
        public int animationClipTotal;
        public int scriptableObjectTotal;
        public int shaderTotal;
        public int shaderBroken;
        public int computeShaderTotal;
        public List<string> assemblyNames = new List<string>();
        public List<string> errors = new List<string>();
    }

    [Serializable]
    public class PlayReport
    {
        public string scene;
        public bool enteredPlayMode;
        public float playedSeconds;
        public int errorCount;
        public int exceptionCount;
        public int assertCount;
        public List<string> errorSamples = new List<string>();
        public bool screenshotSaved;
        public string screenshotPath;
        public int activeRootObjects;
        public int activeCameras;
        public bool activeSceneValid;
    }

    [Serializable]
    public class PlayCollection
    {
        public List<PlayReport> reports = new List<PlayReport>();
    }

    public static class RecoveryValidator
    {
        private const string StaticOut = "D:/unity/dashres/recovery/reports/validation_static.json";
        private const string PlayOut = "D:/unity/dashres/recovery/reports/validation_play.json";
        private const string ShotDir = "D:/unity/dashres/recovery/reports/screenshots";

        public static void RunStatic()
        {
            var report = new StaticReport();
            try
            {
                BuildStaticReport(report);
            }
            catch (Exception ex)
            {
                report.errors.Add("FATAL: " + ex);
                Debug.LogException(ex);
            }
            WriteJson(StaticOut, report);
            Debug.Log("[RecoveryValidator] static report written: " + StaticOut);
            EditorApplication.Exit(report.errors.Count == 0 ? 0 : 2);
        }

        private static void BuildStaticReport(StaticReport r)
        {
            r.unityVersion = Application.unityVersion;
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            r.renderPipeline = rp != null ? rp.GetType().FullName + " (" + rp.name + ")" : "null (Built-in)";
            var qrp = QualitySettings.renderPipeline;
            r.qualityRenderPipeline = qrp != null ? qrp.GetType().FullName + " (" + qrp.name + ")" : "null";
            r.colorSpace = PlayerSettings.colorSpace.ToString();
            r.activeInputHandler = "n/a";

            foreach (var s in EditorBuildSettings.scenes) r.buildScenes.Add(s.path + (s.enabled ? " [enabled]" : " [disabled]"));

            // scripts / assemblies
            var asms = CompilationPipeline.GetAssemblies(AssembliesType.Editor);
            foreach (var a in asms) r.assemblyNames.Add(a.name);
            var playerAsms = CompilationPipeline.GetAssemblies(AssembliesType.Player);
            foreach (var a in playerAsms) if (!r.assemblyNames.Contains(a.name)) r.assemblyNames.Add(a.name);

            // all asset counts
            var allGuids = AssetDatabase.FindAssets("", new[] { "Assets" });
            r.totalAssets = allGuids.Length;
            var typeCounts = new Dictionary<string, int>();
            foreach (var g in allGuids)
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (AssetDatabase.IsValidFolder(p)) continue;
                var main = AssetDatabase.LoadMainAssetAtPath(p);
                var key = main != null ? main.GetType().Name : Path.GetExtension(p).ToLowerInvariant();
                typeCounts.TryGetValue(key, out var c);
                typeCounts[key] = c + 1;
            }
            r.assetTypeCounts = typeCounts.OrderByDescending(k => k.Value).Select(k => new StatItem { name = k.Key, count = k.Value }).ToList();

            // scenes
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                var sr = InspectScene(s.path);
                r.scenes.Add(sr);
                if (!sr.opened) r.errors.Add("scene open failed: " + s.path);
            }

            // prefabs
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go == null) { r.errors.Add("prefab load failed: " + p); continue; }
                r.prefabTotal++;
                int miss = 0;
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    foreach (var c in t.GetComponents<Component>())
                        if (c == null) miss++;
                }
                if (miss > 0) { r.prefabWithMissingScripts++; r.prefabMissingScripts += miss; r.errors.Add("prefab missing scripts(" + miss + "): " + p); }
            }

            // materials
            var shaderUse = new Dictionary<string, int>();
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { r.materialBrokenShader++; r.errors.Add("material load failed: " + p); continue; }
                r.materialTotal++;
                if (m.shader == null) { r.materialBrokenShader++; r.errors.Add("material null shader: " + p); continue; }
                if (m.shader.name.Contains("InternalErrorShader")) { r.materialErrorShader++; r.errors.Add("material error shader: " + p); }
                shaderUse.TryGetValue(m.shader.name, out var c);
                shaderUse[m.shader.name] = c + 1;
            }
            r.materialShaderUsage = shaderUse.OrderByDescending(k => k.Value).Select(k => new StatItem { name = k.Key, count = k.Value }).ToList();

            // textures
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (t == null) { r.textureBroken++; r.errors.Add("texture load failed: " + p); continue; }
                r.textureTotal++;
                if (t.width <= 0 || t.height <= 0) { r.textureBroken++; r.errors.Add("texture zero size: " + p); }
            }

            // sprites
            foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp == null) { r.spriteBroken++; r.errors.Add("sprite load failed: " + p); continue; }
                r.spriteTotal++;
                if (sp.texture == null) { r.spriteBroken++; r.errors.Add("sprite null texture: " + p); }
            }

            // audio
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var a = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (a == null) { r.audioBroken++; r.errors.Add("audio load failed: " + p); continue; }
                r.audioTotal++;
                if (a.length <= 0f || a.frequency <= 0) { r.audioBroken++; r.errors.Add("audio invalid: " + p); }
            }

            // fonts
            foreach (var g in AssetDatabase.FindAssets("t:Font", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var f = AssetDatabase.LoadAssetAtPath<Font>(p);
                if (f == null) { r.fontBroken++; r.errors.Add("font load failed: " + p); continue; }
                r.fontTotal++;
            }

            // shaders
            foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var s = AssetDatabase.LoadAssetAtPath<Shader>(p);
                if (s == null) { r.shaderBroken++; r.errors.Add("shader load failed: " + p); continue; }
                r.shaderTotal++;
            }
            foreach (var g in AssetDatabase.FindAssets("t:ComputeShader", new[] { "Assets" })) r.computeShaderTotal++;

            // animation / scriptable objects
            foreach (var g in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets" })) r.animatorControllerTotal++;
            foreach (var g in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" })) r.animationClipTotal++;
            foreach (var g in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets" })) r.scriptableObjectTotal++;
        }

        private static SceneReport InspectScene(string path)
        {
            var sr = new SceneReport { path = path };
            try
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                sr.opened = scene.IsValid();
                sr.sceneName = scene.name;
                var scripts = new Dictionary<string, int>();
                var brokenExamples = new Dictionary<string, int>();
                var missingExamples = new Dictionary<string, int>();

                foreach (var root in scene.GetRootGameObjects())
                {
                    sr.rootObjects++;
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        var go = t.gameObject;
                        sr.gameObjects++;
                        if (PrefabUtility.IsPrefabAssetMissing(go))
                            sr.missingPrefabInstances++;

                        var comps = go.GetComponents<Component>();
                        foreach (var c in comps)
                        {
                            sr.components++;
                            if (c == null)
                            {
                                sr.missingScripts++;
                                var key = go.name + " <- " + (t.parent != null ? t.parent.name : "<root>");
                                missingExamples.TryGetValue(key, out var mc);
                                missingExamples[key] = mc + 1;
                                continue;
                            }
                            if (c is MonoBehaviour mb)
                            {
                                var asm = mb.GetType().Assembly.GetName().Name;
                                if (asm == "Assembly-CSharp")
                                {
                                    sr.customMonoBehaviours++;
                                    scripts.TryGetValue(mb.GetType().Name, out var sc);
                                    scripts[mb.GetType().Name] = sc + 1;
                                }
                                else if (asm == "UnityEngine.UI")
                                {
                                    sr.uiMonoBehaviours++;
                                }
                            }
                            if (c is SpriteRenderer) sr.spriteRenderers++;
                            if (c is MeshRenderer) sr.meshRenderers++;
                            if (c is MeshFilter) sr.meshFilters++;
                            if (c is Camera) sr.cameras++;
                            if (c is Canvas) sr.canvases++;
                            if (c is AudioSource) sr.audioSources++;
                            if (c is Animator) sr.animators++;
                            if (c is ParticleSystem) sr.particleSystems++;
                            if (c is Rigidbody2D) sr.rigidbodies2D++;
                            if (c is Collider2D) sr.colliders2D++;

                            // scan serialized object for unresolved references
                            try
                            {
                                var so = new SerializedObject(c);
                                var it = so.GetIterator();
                                while (it.NextVisible(true))
                                {
                                    if (it.propertyType == SerializedPropertyType.ObjectReference)
                                    {
                                        if (it.objectReferenceInstanceIDValue != 0 && it.objectReferenceValue == null)
                                        {
                                            sr.brokenObjectRefs++;
                                            var key = c.GetType().Name + "." + it.propertyPath;
                                            brokenExamples.TryGetValue(key, out var bc);
                                            brokenExamples[key] = bc + 1;
                                        }
                                    }
                                }
                            }
                            catch (Exception)
                            {
                                // some native components cannot be serialized; ignore
                            }
                        }
                    }
                }
                sr.topScripts = scripts.OrderByDescending(k => k.Value).Select(k => new StatItem { name = k.Key, count = k.Value }).ToList();
                sr.brokenRefExamples = brokenExamples.OrderByDescending(k => k.Value).Take(15).Select(k => new StatItem { name = k.Key, count = k.Value }).ToList();
                sr.missingScriptExamples = missingExamples.OrderByDescending(k => k.Value).Take(10).Select(k => new StatItem { name = k.Key, count = k.Value }).ToList();
            }
            catch (Exception ex)
            {
                sr.opened = false;
                sr.topScripts.Add(new StatItem { name = "EXCEPTION: " + ex.Message, count = 0 });
            }
            return sr;
        }

        // ---------------- Play mode smoke test (domain-reload safe) ----------------
        private static void WriteJson(string path, object obj)
        {
            var dir = Path.GetDirectoryName(path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, JsonUtility.ToJson(obj, true), new UTF8Encoding(false));
        }

        // 由 -executeMethod 调用；真正的 Play Mode 状态机在 PlayValidationDriver（跨域重载安全）
        public static void RunPlay()
        {
            PlayValidationDriver.RunPlay();
        }
    }

    // 进入 Play Mode 会触发域重载（domain reload），静态字段与事件订阅都会丢失。
    // 因此使用 SessionState（进程内、跨域重载保留）驱动状态机，并用 [InitializeOnLoad] 在重载后重新挂接。
    [InitializeOnLoad]
    public static class PlayValidationDriver
    {
        private const string KActive = "RV_Play_Active";
        private const string KIndex = "RV_Play_Index";
        private const string KReports = "RV_Play_Reports";
        private static readonly string[] PlayScenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Level_01.unity", "Assets/Scenes/Level_02.unity" };
        private const string PlayOut = "D:/unity/dashres/recovery/reports/validation_play.json";
        private const string ShotDir = "D:/unity/dashres/recovery/reports/screenshots";
        private const float WaitSeconds = 7f;

        private static bool _hooked;
        private static int _logErrors, _logExceptions, _logAsserts;
        private static List<string> _samples = new List<string>();
        private static double _startTime;
        private static int _frames;

        static PlayValidationDriver()
        {
            EditorApplication.playModeStateChanged += OnStateChanged;
            if (SessionState.GetBool(KActive, false))
            {
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                    HookPlay();
            }
        }

        public static void RunPlay()
        {
            Directory.CreateDirectory(ShotDir);
            SessionState.SetBool(KActive, true);
            SessionState.SetInt(KIndex, 0);
            SessionState.SetString(KReports, JsonUtility.ToJson(new PlayCollection()));
            EditorSceneManager.OpenScene(PlayScenes[0], OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        private static void OnStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(KActive, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                HookPlay();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += AdvanceToNext;
            }
        }

        private static void HookPlay()
        {
            if (_hooked) return;
            _hooked = true;
            _logErrors = _logExceptions = _logAsserts = 0;
            _samples = new List<string>();
            _frames = 0;
            _startTime = EditorApplication.timeSinceStartup;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += OnUpdate;
            Debug.Log("[RecoveryValidator] play mode entered for " + SceneManager.GetActiveScene().path);
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (type == LogType.Error) _logErrors++;
            else if (type == LogType.Exception) _logExceptions++;
            else _logAsserts++;
            if (_samples.Count < 30)
            {
                string extra = type == LogType.Exception ? " | " + FirstLine(stackTrace) : "";
                _samples.Add("[" + type + "] " + condition + extra);
            }
        }

        private static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int i = s.IndexOf('\n');
            return i > 0 ? s.Substring(0, i) : s;
        }

        private static void OnUpdate()
        {
            if (!SessionState.GetBool(KActive, false)) return;
            _frames++;
            double elapsed = EditorApplication.timeSinceStartup - _startTime;
            if ((elapsed >= WaitSeconds && _frames > 30) || elapsed > 45.0)
                FinishPlay((float)elapsed);
        }

        private static void FinishPlay(float elapsed)
        {
            Application.logMessageReceived -= OnLog;
            EditorApplication.update -= OnUpdate;
            _hooked = false;

            var scene = SceneManager.GetActiveScene();
            var report = new PlayReport
            {
                scene = scene.path,
                enteredPlayMode = EditorApplication.isPlaying,
                playedSeconds = elapsed,
                errorCount = _logErrors,
                exceptionCount = _logExceptions,
                assertCount = _logAsserts,
                errorSamples = new List<string>(_samples),
                activeSceneValid = scene.IsValid(),
                activeRootObjects = scene.IsValid() ? scene.rootCount : 0,
                activeCameras = Camera.allCamerasCount
            };

            try
            {
                var cam = Camera.main != null ? Camera.main : Camera.allCameras.FirstOrDefault();
                if (cam != null)
                {
                    int w = 1280, h = 720;
                    var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                    var prev = cam.targetTexture;
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    cam.targetTexture = prev;
                    var sp = Path.Combine(ShotDir, scene.name + "_camera.png");
                    File.WriteAllBytes(sp, tex.EncodeToPNG());
                    report.screenshotSaved = true;
                    report.screenshotPath = sp;
                    UnityEngine.Object.Destroy(tex);
                    rt.Release();
                }
            }
            catch (Exception ex)
            {
                report.errorSamples.Add("SCREENSHOT FAILED: " + ex.Message);
            }

            Debug.Log("[RecoveryValidator] play finished for " + scene.path + " errors=" + _logErrors + " exceptions=" + _logExceptions + " asserts=" + _logAsserts);
            var col = JsonUtility.FromJson<PlayCollection>(SessionState.GetString(KReports, "{}"));
            if (col == null) col = new PlayCollection();
            if (col.reports == null) col.reports = new List<PlayReport>();
            col.reports.Add(report);
            SessionState.SetString(KReports, JsonUtility.ToJson(col));
            EditorApplication.ExitPlaymode();
        }

        private static void AdvanceToNext()
        {
            if (!SessionState.GetBool(KActive, false)) return;
            int next = SessionState.GetInt(KIndex, 0) + 1;
            if (next >= PlayScenes.Length)
            {
                var col = JsonUtility.FromJson<PlayCollection>(SessionState.GetString(KReports, "{}"));
                if (col == null) col = new PlayCollection();
                if (col.reports == null) col.reports = new List<PlayReport>();
                File.WriteAllText(PlayOut, JsonUtility.ToJson(col, true), new UTF8Encoding(false));
                Debug.Log("[RecoveryValidator] play report written: " + PlayOut + " scenes=" + col.reports.Count);
                SessionState.SetBool(KActive, false);
                EditorApplication.Exit(0);
                return;
            }
            SessionState.SetInt(KIndex, next);
            EditorSceneManager.OpenScene(PlayScenes[next], OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }
    }
}
