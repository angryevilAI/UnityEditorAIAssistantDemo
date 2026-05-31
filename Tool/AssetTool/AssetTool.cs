using UnityEngine;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class AssetTool
    {
        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            ToolRegister.AddSyncTool("GetSelectedAssetInfo",
            "获取用户当前在 Project 面板中选中的资产（包括文件、脚本、预制体、文件夹等）的信息。",
            null,
            GetSelectedAssetInfo);
        }
    }
}