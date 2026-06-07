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
        /// 批量创建文件夹，所有 AssetDatabase 操作合并后统一刷新
        /// </summary>
        public static string CreateDirectories(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("paths"))
                    return "请提供 paths 参数（文件夹路径列表）";

                var pathsArray = argsJson["paths"] as JArray;
                if (pathsArray == null || pathsArray.Count == 0)
                    return "文件夹路径列表不能为空";

                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine($"AI 助手请求批量创建 {pathsArray.Count} 个文件夹:");
                confirmMsg.AppendLine();
                foreach (var pathToken in pathsArray)
                {
                    confirmMsg.AppendLine($"  \u2022 {pathToken}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append("允许执行吗？");

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认 - 批量创建文件夹",
                    confirmMsg.ToString(),
                    "确定",
                    "取消"
                );

                if (!confirm)
                    return "用户拒绝了批量创建文件夹操作";

                // 暂停 AssetDatabase 自动刷新，批量执行完后一次性刷新
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var pathToken in pathsArray)
                    {
                        try
                        {
                            string path = pathToken.ToString().Replace("\\", "/");

                            if (!path.StartsWith("Assets/") && !path.StartsWith("Assets"))
                            {
                                resultBuilder.AppendLine($"[跳过] {path} - 只能在 Assets 目录下创建");
                                failCount++;
                                continue;
                            }

                            if (AssetDatabase.IsValidFolder(path))
                            {
                                resultBuilder.AppendLine($"[跳过] {path} - 已存在");
                                failCount++;
                                continue;
                            }

                            string parentPath = Path.GetDirectoryName(path).Replace("\\", "/");
                            string folderName = Path.GetFileName(path);

                            if (!AssetDatabase.IsValidFolder(parentPath))
                            {
                                CreateDirectoryRecursive(parentPath);
                            }

                            string guid = AssetDatabase.CreateFolder(parentPath, folderName);
                            if (string.IsNullOrEmpty(guid))
                            {
                                resultBuilder.AppendLine($"[失败] {path}");
                                failCount++;
                            }
                            else
                            {
                                resultBuilder.AppendLine($"[成功] {path}");
                                successCount++;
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

                return $"批量创建文件夹完成: 成功 {successCount} 个, 失败 {failCount} 个\n{resultBuilder.ToString()}";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }

        private static void CreateDirectoryRecursive(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "Assets")
                return;

            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(parent))
                CreateDirectoryRecursive(parent);

            string folderName = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}