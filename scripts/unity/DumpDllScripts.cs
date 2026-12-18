// Temporary tool: dump MonoScript (fileID -> class) map for plugin DLLs so we can remap m_Script references.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class DumpDllScripts
{
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.Append("{\n\"entries\":[\n");
        bool first = true;
        foreach (var guid in AssetDatabase.FindAssets("", new[] { "Assets/Plugins" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (!p.EndsWith(".dll")) continue;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
            {
                var ms = o as MonoScript;
                if (ms == null) continue;
                var cls = ms.GetClass();
                if (cls == null) continue;
                string g2; long fid;
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ms, out g2, out fid)) continue;
                if (!first) sb.Append(",\n");
                first = false;
                sb.Append("{\"dll\":\"").Append(p).Append("\",\"guid\":\"").Append(g2).Append("\",\"fileId\":").Append(fid).Append(",\"class\":\"").Append(cls.FullName.Replace("+", ".")).Append("\",\"assembly\":\"").Append(cls.Assembly.GetName().Name).Append("\"}");
            }
        }
        sb.Append("\n]\n}\n");
        System.IO.File.WriteAllText("D:/unity/dashres/recovery/reports/dll_monoscript_map.json", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[DumpDllScripts] written");
    }
}
