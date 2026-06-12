using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        /// <summary>
        /// 批量写入文本内容到多个文件，所有文件写入完成后统一刷新。
        /// 可以用来批量生成脚本、Shader代码或配置文件。
        /// </summary>
        public async Task<string> WriteFiles(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("files"))
                    return "请提供 files 参数（文件列表）";

                var filesArray = argsJson["files"] as JArray;
                if (filesArray == null || filesArray.Count == 0)
                    return "文件列表不能为空";

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                StringBuilder resultBuilder = new StringBuilder();
                int successCount = 0;
                int failCount = 0;

                // 先构建确认信息
                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine($"AI 助手请求批量写入 {filesArray.Count} 个文件:");
                confirmMsg.AppendLine();
                foreach (var fileToken in filesArray)
                {
                    var fileObj = fileToken as JObject;
                    if (fileObj == null || !fileObj.ContainsKey("file_path")) continue;
                    string fp = fileObj["file_path"].ToString();
                    confirmMsg.AppendLine($"{fp}");
                }
                confirmMsg.AppendLine();
                confirmMsg.Append("允许执行吗？");

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认 - 批量写入",
                    confirmMsg.ToString(),
                    "确定",
                    "取消"
                );

                if (!confirm)
                    return "用户拒绝了批量写文件操作";

                // 执行批量写入
                foreach (var fileToken in filesArray)
                {
                    try
                    {
                        var fileObj = fileToken as JObject;
                        if (fileObj == null || !fileObj.ContainsKey("file_path") || !fileObj.ContainsKey("content") || !fileObj.ContainsKey("write_type"))
                        {
                            failCount++;
                            resultBuilder.AppendLine($"第{successCount + failCount}个写入操作失败。缺少 file_path 或 content 参数 或 write_type 参数");
                            continue;
                        }

                        var filePath = fileObj["file_path"].ToString();
                        var content = fileObj["content"].ToString();
                        var write_type = fileObj["write_type"].ToString();
                        if (write_type != "replace" && write_type != "overwrite")
                        {
                            failCount++;
                            resultBuilder.AppendLine($"第{successCount + failCount}个写入操作失败。write_type必须为replace和overwrite其中之一，当前为{write_type}。");
                            continue;
                        }

                        string absFilePath = Path.GetFullPath(Path.Combine(projectRoot, filePath));

                        if (!absFilePath.StartsWith(projectRoot))
                        {
                            failCount++;
                            resultBuilder.AppendLine($"第{successCount + failCount}个写入操作失败。 {filePath} - 不允许写入项目外部");
                            continue;
                        }

                        Directory.CreateDirectory(Path.GetDirectoryName(absFilePath));
                        string replaceContent = null;

                        if (write_type == "replace")
                        {
                            if (!fileObj.ContainsKey("replace_content"))
                            {
                                failCount++;
                                resultBuilder.AppendLine($"第{successCount + failCount}个写入操作失败。replace模式下必须传入replace_content参数");
                                continue;
                            }

                            if (!File.Exists(absFilePath))
                            {
                                failCount++;
                                resultBuilder.AppendLine($"第{successCount + failCount}个写入操作失败。{filePath} 文件不存在，无法执行 replace 操作。如需创建新文件，请使用 overwrite 模式。");
                                continue;
                            }

                            replaceContent = fileObj["replace_content"].ToString();
#if UNITY_2021_2_OR_NEWER
                            string originalText = await File.ReadAllTextAsync(absFilePath);
#else
                            string originalText = await Task.Run(() => File.ReadAllText(absFilePath));
#endif
                            string originalNormText = originalText.Replace("\r\n", "\n");
                            string replaceNormText = replaceContent.Replace("\r\n", "\n");
                            if (!originalNormText.Contains(replaceNormText))
                            {
                                failCount++;
                                resultBuilder.AppendLine($"第{successCount + failCount}个写入操作失败。{filePath} - 无法在原文件中找到指定的 replace_content 代码块，请检查上下文缩进是否完全一致。");
                                continue;
                            }
                            string newText = originalNormText.Replace(replaceNormText, content);
#if UNITY_2021_2_OR_NEWER
                            await File.WriteAllTextAsync(absFilePath, newText);
#else
                            await Task.Run(() => File.WriteAllText(absFilePath, newText));
#endif
                        }
                        else
                        {
#if UNITY_2021_2_OR_NEWER
                            await File.WriteAllTextAsync(absFilePath, content);
#else
                            await Task.Run(() => File.WriteAllText(absFilePath, content));
#endif
                        }
                        successCount++;
                        resultBuilder.AppendLine($"第{successCount + failCount}个写入操作成功。{filePath}");
                    }
                    catch (Exception ex)
                    {
                        failCount++;
                        resultBuilder.AppendLine($"第{successCount + failCount}个写入操作失败。 写入时发生错误: {ex.Message}");
                    }
                }

                if (successCount > 0)
                {
                    AssetModificationTracker.MarkAssetModified();
                }

                return $"批量写入完成: 成功 {successCount} 个, 失败 {failCount} 个\n{resultBuilder}\n如果写入了C#代码一定要停止这次对话让Unity刷新资产！！！！";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}
