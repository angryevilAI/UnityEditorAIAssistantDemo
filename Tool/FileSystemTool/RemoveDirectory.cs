using Newtonsoft.Json.Linq;
using UnityEngine;
using System.IO;
using UnityEditor;
using System;
namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string RemoveDirectory(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("path"))
                {
                    return "请输入正确的路径参数";
                }
                var path = argsJson["path"].ToString();
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absolutePath = Path.GetFullPath(Path.Combine(projectRoot, path));
                if (!Directory.Exists(absolutePath))
                {
                    return $"文件夹:{path}不存在！";
                }
                if (!absolutePath.StartsWith(projectRoot))
                {
                    return "安全限制：不允许删除项目外部的文件夹！";
                }
                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    $"AI 助手请求删除文件夹: '{absolutePath}'\n\n警告：这将永久删除该文件夹及其内部的所有文件！\n你确定要删除它吗？",
                    "确定删除",
                    "取消"
                );
                if (confirm)
                {
                    Directory.Delete(absolutePath,true);
                    string metaPath = absolutePath + ".meta";
                    if (File.Exists(metaPath))
                    {
                        File.Delete(metaPath);
                    }
                    LLMEditorAssistant.pendingAssetRefresh=true;
                    return $"已删除文件夹:{path}";
                }
                else
                {
                    return "用户取消了删除操作";
                }
            }
            catch (Exception e)
            {
                return $"发生错误：{e.Message}";
            }
        }
    }
}
