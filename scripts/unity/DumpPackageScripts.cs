// Temporary tool: authoritative class -> package MonoScript GUID map for the URP packages.
using System.Text;
using UnityEditor;
using UnityEngine;

public static class DumpPackageScripts
{
    public static void Run()
    {
        var sb = new StringBuilder();
        sb.Append("{\n\"entries\":[\n");
        bool first = true;
        foreach (var p in AssetDatabase.GetAllAssetPaths())
        {
            if (!p.StartsWith("Packages/com.unity.render-pipelines.")) continue;
            if (!p.EndsWith(".cs")) continue;
            var ms = AssetDatabase.LoadAssetAtPath<MonoScript>(p);
            if (ms == null) continue;
            var cls = ms.GetClass();
            if (cls == null) continue;
            string g; long fid;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ms, out g, out fid)) continue;
            if (!first) sb.Append(",\n");
            first = false;
            sb.Append("{\"path\":\"").Append(p).Append("\",\"guid\":\"").Append(g).Append("\",\"fileId\":").Append(fid).Append(",\"class\":\"").Append(cls.FullName.Replace("+", ".")).Append("\",\"assembly\":\"").Append(cls.Assembly.GetName().Name).Append("\"}");
        }
        sb.Append("\n]\n}\n");
        System.IO.File.WriteAllText("D:/unity/dashres/recovery/reports/package_monoscript_map.json", sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[DumpPackageScripts] written");
    }
}
