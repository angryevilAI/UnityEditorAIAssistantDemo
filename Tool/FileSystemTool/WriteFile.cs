using Newtonsoft.Json.Linq;
using UnityEngine;
using System;
using System.IO;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string WriteFile(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("filePath"))
                {
                    return "请输入正确的文件路径参数";
                }
                if (!argsJson.ContainsKey("content"))
                {
                    return "请输入正确的文件内容参数";
                }

                var filePath = argsJson["filePath"].ToString();
                var content = argsJson["content"].ToString();

                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absFilePath = Path.GetFullPath(Path.Combine(projectRoot, filePath));

                if (!absFilePath.StartsWith(projectRoot))
                {
                    return "安全限制：不允许写入项目外部的文件！";
                }

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    $"AI 助手请求写文件: '{absFilePath}'\n\n允许执行吗？",
                    "确定",
                    "取消"
                );
                if (confirm)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(absFilePath));

                    // 写入文件
                    File.WriteAllText(absFilePath, content);

                    LLMEditorAssistant.pendingAssetRefresh = true;

                    return $"写入文件:{filePath}成功! (操作已挂起，对话结束后将统一刷新资产面板)";
                }
                else
                {
                    return "用户拒绝了写文件操作";
                }
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}