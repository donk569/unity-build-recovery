// RecoveryRepair.cs — 人工新增修复工具（非原游戏内容）
// 用途：移除因替换玩家版 URP 插件为官方 URP 包而遗留的 Missing Script 组件。
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RecoveryRepair
{
    public static void Run()
    {
        int removed = 0;
        foreach (var path in new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Level_01.unity", "Assets/Scenes/Level_02.unity" })
        {
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var root in sc.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            EditorSceneManager.SaveScene(sc);
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var contents = PrefabUtility.LoadPrefabContents(p);
            int n = 0;
            foreach (var t in contents.GetComponentsInChildren<Transform>(true))
                n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            if (n > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(contents, p);
                removed += n;
            }
            PrefabUtility.UnloadPrefabContents(contents);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[RecoveryRepair] removed missing scripts: " + removed);
    }
}
