// ShaderRepair.cs — 人工新增修复工具（非原游戏内容）
// 用途：AssetRipper 从构建包反编译导出的 URP Shader 资产（Assets/Shader/*.shader）不完整
//       （例如 2D Sprite 着色器只剩 1 个 pass），导致材质/渲染器引用后画面发黑或花屏。
//       本工具把材质与 ScriptableObject（Renderer2DData / URP Asset / PostProcessData 等）中
//       指向这些导出 Shader 的引用，按 Shader 名称重定向到官方 URP 包内同名 Shader，
//       然后删除与包内同名的导出 Shader 资产，避免运行期 Shader.Find 取到坏版本。
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ShaderRepair
{
    public static void Run()
    {
        var pkg = new Dictionary<string, Shader>();
        foreach (var p in AssetDatabase.GetAllAssetPaths())
        {
            if (!p.StartsWith("Packages/com.unity.render-pipelines.") || !p.EndsWith(".shader")) continue;
            var s = AssetDatabase.LoadAssetAtPath<Shader>(p);
            if (s == null || string.IsNullOrEmpty(s.name)) continue;
            if (!pkg.ContainsKey(s.name)) pkg[s.name] = s;
        }
        var log = new StringBuilder();
        log.Append("packageShaders=").Append(pkg.Count).Append("\n");

        // 1) materials
        int matFixed = 0, matSkipped = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null || m.shader == null) continue;
            var sp = AssetDatabase.GetAssetPath(m.shader);
            if (!sp.StartsWith("Assets/Shader/")) continue;
            Shader target;
            if (pkg.TryGetValue(m.shader.name, out target))
            {
                m.shader = target;
                EditorUtility.SetDirty(m);
                matFixed++;
                log.Append("MAT ").Append(p).Append(" -> ").Append(target.name).Append("\n");
            }
            else { matSkipped++; log.Append("MAT_KEEP ").Append(p).Append(" (").Append(m.shader.name).Append(")\n"); }
        }

        // 2) ScriptableObjects / other assets referencing exported shaders
        int soFixed = 0, soSkipped = 0;
        foreach (var g in AssetDatabase.FindAssets("", new[] { "Assets" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (!p.EndsWith(".asset")) continue;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
            {
                if (o == null || o is Material) continue;
                var so = new SerializedObject(o);
                var it = so.GetIterator();
                bool changed = false;
                while (it.NextVisible(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var v = it.objectReferenceValue as Shader;
                    if (v == null) continue;
                    var sp = AssetDatabase.GetAssetPath(v);
                    if (!sp.StartsWith("Assets/Shader/")) continue;
                    Shader target;
                    if (pkg.TryGetValue(v.name, out target))
                    {
                        it.objectReferenceValue = target;
                        changed = true;
                        soFixed++;
                        log.Append("SO ").Append(p).Append(" ").Append(it.propertyPath).Append(" -> ").Append(target.name).Append("\n");
                    }
                    else { soSkipped++; log.Append("SO_KEEP ").Append(p).Append(" ").Append(it.propertyPath).Append(" (").Append(v.name).Append(")\n"); }
                }
                if (changed) { so.ApplyModifiedProperties(); EditorUtility.SetDirty(o); }
            }
        }
        AssetDatabase.SaveAssets();

        // 3) delete exported shader assets that duplicate package shaders
        int deleted = 0;
        var toDelete = new List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shader" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var s = AssetDatabase.LoadAssetAtPath<Shader>(p);
            if (s != null && pkg.ContainsKey(s.name)) toDelete.Add(p);
        }
        foreach (var p in toDelete)
        {
            if (AssetDatabase.DeleteAsset(p)) { deleted++; log.Append("DELETED ").Append(p).Append("\n"); }
        }
        AssetDatabase.Refresh();
        log.Append("materialsFixed=").Append(matFixed).Append(" materialsKept=").Append(matSkipped)
           .Append(" soRefsFixed=").Append(soFixed).Append(" soRefsKept=").Append(soSkipped)
           .Append(" deletedDuplicateShaders=").Append(deleted).Append("\n");
        System.IO.File.WriteAllText("D:/unity/dashres/recovery/reports/shader_repair.log", log.ToString(), new UTF8Encoding(false));
        Debug.Log("[ShaderRepair] done: " + matFixed + " materials, " + soFixed + " so refs, " + deleted + " shaders deleted");
    }
}
