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
        /// 批量移动文件夹，所有 AssetDatabase 操作合并后统一刷新
        /// </summary>
        public static string MoveDirectories(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("folderMoves"))
                    return "请提供 folderMoves 参数（移动操作列表）";

                var movesArray = argsJson["folderMoves"] as JArray;
                if (movesArray == null || movesArray.Count == 0)
                    return "移动操作列表不能为空";

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine($"AI 助手请求批量移动 {movesArray.Count} 个文件夹:");
                confirmMsg.AppendLine();
                foreach (var moveToken in movesArray)
                {
                    var moveObj = moveToken as JObject;
                    if (moveObj == null) continue;
                    string from = moveObj.Value<string>("origin_path") ?? "?";
                    string to = moveObj.Value<string>("target_path") ?? "?";
                    confirmMsg.AppendLine($"  \u2022 {from} \u2192 {to}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append("允许执行吗？");

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认 - 批量移动文件夹",
                    confirmMsg.ToString(),
                    "确定",
                    "取消"
                );

                if (!confirm)
                    return "用户拒绝了批量移动文件夹操作";

                // 暂停 AssetDatabase 自动刷新，批量执行完后一次性刷新
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var moveToken in movesArray)
                    {
                        try
                        {
                            var moveObj = moveToken as JObject;
                            if (moveObj == null)
                            {
                                resultBuilder.AppendLine($"[失败] 无效的移动操作格式");
                                failCount++;
                                continue;
                            }

                            string originPath = moveObj.Value<string>("origin_path")?.Replace("\\", "/");
                            string targetPath = moveObj.Value<string>("target_path")?.Replace("\\", "/");

                            if (string.IsNullOrEmpty(originPath) || string.IsNullOrEmpty(targetPath))
                            {
                                resultBuilder.AppendLine($"[跳过] 缺少 origin_path 或 target_path");
                                failCount++;
                                continue;
                            }

                            if (!originPath.StartsWith("Assets/") && !originPath.StartsWith("Assets"))
                            {
                                resultBuilder.AppendLine($"[跳过] {originPath} - 不允许操作项目外部");
                                failCount++;
                                continue;
                            }

                            if (!AssetDatabase.IsValidFolder(originPath))
                            {
                                resultBuilder.AppendLine($"[跳过] {originPath} - 文件夹不存在");
                                failCount++;
                                continue;
                            }

                            if (AssetDatabase.IsValidFolder(targetPath))
                            {
                                resultBuilder.AppendLine($"[跳过] {targetPath} - 目标已存在同名文件夹");
                                failCount++;
                                continue;
                            }

                            string absTargetPath = Path.GetFullPath(Path.Combine(projectRoot, targetPath));
                            if (File.Exists(absTargetPath))
                            {
                                resultBuilder.AppendLine($"[跳过] {targetPath} - 目标被文件占用");
                                failCount++;
                                continue;
                            }

                            string targetParent = Path.GetDirectoryName(targetPath).Replace("\\", "/");
                            if (!string.IsNullOrEmpty(targetParent) && !AssetDatabase.IsValidFolder(targetParent))
                            {
                                string absTargetParent = Path.GetFullPath(Path.Combine(projectRoot, targetParent));
                                Directory.CreateDirectory(absTargetParent);
                            }

                            string error = AssetDatabase.MoveAsset(originPath, targetPath);
                            if (!string.IsNullOrEmpty(error))
                            {
                                resultBuilder.AppendLine($"[失败] {originPath} \u2192 {targetPath}: {error}");
                                failCount++;
                            }
                            else
                            {
                                resultBuilder.AppendLine($"[成功] {originPath} \u2192 {targetPath}");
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

                return $"批量移动文件夹完成: 成功 {successCount} 个, 失败 {failCount} 个\n{resultBuilder.ToString()}";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}