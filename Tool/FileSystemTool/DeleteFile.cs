using UnityEngine;
using Newtonsoft.Json.Linq;
using System.IO;
using System;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string DeleteFile(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("filePath"))
                {
                    return "请输入正确的文件路径参数！";
                }
                string filePath = argsJson["filePath"].ToString();
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absFilePath = Path.GetFullPath(Path.Combine(projectRoot, filePath));
                if (!File.Exists(absFilePath))
                {
                    return $"文件:{filePath}不存在!";
                }
                if (!absFilePath.StartsWith(projectRoot))
                {
                    return "安全限制：不允许删除项目外部的文件！";
                }
                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    $"AI 助手请求删除文件: '{absFilePath}'\n\n警告：这将永久删除该文件！\n你确定要删除它吗？",
                    "确定删除",
                    "取消"
                );
                if(confirm)
                {
                    File.Delete(absFilePath);
                    LLMEditorAssistant.pendingAssetRefresh=true;
                    return $"成功删除了文件:{filePath}";
                }
                else
                {
                    return "用户取消了删除操作";
                }
            }
            catch(Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}