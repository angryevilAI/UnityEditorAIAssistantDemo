using UnityEngine;
using Newtonsoft.Json.Linq;
using System.IO;
using System;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string CreateDirectory(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("path"))
                {
                    return "请提供路径";
                }
                string path = argsJson["path"].ToString();
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absolutePath = Path.GetFullPath(Path.Combine(projectRoot, path));
                if (!absolutePath.StartsWith(projectRoot))
                {
                    return "安全限制：不允许读取项目外部！";
                }
                if (Directory.Exists(absolutePath))
                {
                    return "文件夹已存在！";
                }
                Directory.CreateDirectory(absolutePath);
                AssetDatabase.Refresh();
                return $"已创建文件夹{path}";
            }
            catch (Exception e)
            {
                return $"发生错误：{e.Message}";
            }
        }
    }
}
