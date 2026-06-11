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
                    if (fileObj == null || !fileObj.ContainsKey("filePath")) continue;
                    string fp = fileObj["filePath"].ToString();
                    confirmMsg.AppendLine($"  • {fp}");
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
                        if (fileObj == null || !fileObj.ContainsKey("filePath") || !fileObj.ContainsKey("content"))
                        {
                            resultBuilder.AppendLine($"[失败] 缺少 filePath 或 content 参数");
                            failCount++;
                            continue;
                        }

                        var filePath = fileObj["filePath"].ToString();
                        var content = fileObj["content"].ToString();

                        string absFilePath = Path.GetFullPath(Path.Combine(projectRoot, filePath));

                        if (!absFilePath.StartsWith(projectRoot))
                        {
                            resultBuilder.AppendLine($"[跳过] {filePath} - 不允许写入项目外部");
                            failCount++;
                            continue;
                        }
                        Directory.CreateDirectory(Path.GetDirectoryName(absFilePath));
                        #if UNITY_2021_2_OR_NEWER
                        await File.WriteAllTextAsync(absFilePath, content);
                        #else
                        await Task.Run(() => File.WriteAllText(absFilePath, content));
                        #endif
                        resultBuilder.AppendLine($"[成功] {filePath}");
                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        resultBuilder.AppendLine($"[失败] 写入时发生错误: {ex.Message}");
                        failCount++;
                    }
                }

                if (successCount > 0)
                {
                    LLMEditorAssistant.pendingAssetRefresh = true;
                }

                return $"批量写入完成: 成功 {successCount} 个, 失败 {failCount} 个\n{resultBuilder.ToString()}";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}
