using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Text;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class AssetTool
    {
        /// <summary>
        /// 批量删除资产，所有 AssetDatabase 操作合并后统一刷新
        /// </summary>
        public static string DeleteAssets(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("assetPaths"))
                    return "请提供 assetPaths 参数（资产路径列表）";

                var pathsArray = argsJson["assetPaths"] as JArray;
                if (pathsArray == null || pathsArray.Count == 0)
                    return "资产路径列表不能为空";

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine($"AI 助手请求批量删除 {pathsArray.Count} 个资产:");
                confirmMsg.AppendLine();
                foreach (var pathToken in pathsArray)
                {
                    string path = pathToken.ToString();
                    confirmMsg.AppendLine($"  \u2022 {path}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append("警告：这将永久删除这些资产！\n确定要删除吗？");

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认 - 批量删除",
                    confirmMsg.ToString(),
                    "确定删除",
                    "取消"
                );

                if (!confirm)
                    return "用户取消了批量删除操作";

                // 暂停 AssetDatabase 自动刷新，批量执行完后一次性刷新
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var pathToken in pathsArray)
                    {
                        try
                        {
                            string assetPath = pathToken.ToString().Replace("\\", "/");

                            if (!assetPath.StartsWith("Assets/") && !assetPath.StartsWith("Assets"))
                            {
                                resultBuilder.AppendLine($"[跳过] {assetPath} - 不允许操作项目外部");
                                failCount++;
                                continue;
                            }

                            string absPath = Path.GetFullPath(Path.Combine(projectRoot, assetPath));
                            if (!File.Exists(absPath) && !AssetDatabase.IsValidFolder(assetPath))
                            {
                                resultBuilder.AppendLine($"[跳过] {assetPath} - 资产不存在");
                                failCount++;
                                continue;
                            }

                            bool success = AssetDatabase.MoveAssetToTrash(assetPath);
                            if (success)
                            {
                                resultBuilder.AppendLine($"[成功] {assetPath}");
                                successCount++;
                            }
                            else
                            {
                                resultBuilder.AppendLine($"[失败] {assetPath}");
                                failCount++;
                            }
                        }
                        catch (Exception ex)
                        {
                            resultBuilder.AppendLine($"[失败] {ex.Message}");
                            failCount++;
                        }
                    }
                }
                finally
                {
                    AssetDatabase.StopAssetEditing();
                }

                if (successCount > 0)
                {
                    LLMEditorAssistant.pendingAssetRefresh = true;
                }

                return $"批量删除完成: 成功 {successCount} 个, 失败 {failCount} 个\n{resultBuilder.ToString()}";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}