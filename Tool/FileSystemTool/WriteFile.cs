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
                if(!argsJson.ContainsKey("filePath"))
                {
                    return "请输入正确的文件路径参数";
                }
                if(!argsJson.ContainsKey("content"))
                {
                    return "请输入正确的文件内容参数";
                }
                
                var filePath = argsJson["filePath"].ToString();
                var content = argsJson["content"].ToString();
                
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absFilePath = Path.GetFullPath(Path.Combine(projectRoot, filePath));
                
                if(!absFilePath.StartsWith(projectRoot))
                {
                    return "安全限制：不允许写入项目外部的文件！";
                }
                
                // 确保父目录存在，免去 AI 手动建文件夹的麻烦
                Directory.CreateDirectory(Path.GetDirectoryName(absFilePath));
                
                // 写入文件
                File.WriteAllText(absFilePath, content);
                
                // 【核心修复】：不要在这里直接调用 AssetDatabase.Refresh()
                // 而是设置一个标记，让主进程在对话全部结束时再统一刷新
                LLMEditorAssistant.pendingAssetRefresh = true;
                
                return $"写入文件:{filePath}成功! (操作已挂起，对话结束后将统一刷新资产面板)";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}