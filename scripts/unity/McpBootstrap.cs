// McpBootstrap.cs
// 人工新增：仅用于让恢复工程接入当前运行的 MCP for Unity（本地 8080 桥），便于在 GUI 编辑器中驱动验证。
// 不影响游戏逻辑；可在验证完成后删除。
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static class McpBootstrap
{
    public static void Enable()
    {
        EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
        EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
        EditorPrefs.SetString("MCPForUnity.HttpTransportScope", "local");
        try
        {
            var svc = new MCPForUnity.Editor.Services.BridgeControlService();
            Task<bool> t = svc.StartAsync();
            t.ContinueWith(done => Debug.Log("[McpBootstrap] bridge start result: " + (done.IsCompleted ? done.Result.ToString() : done.Status.ToString())));
            Debug.Log("[McpBootstrap] MCP bridge start requested.");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[McpBootstrap] MCP bridge start failed: " + ex);
        }
    }
}
