using Newtonsoft.Json.Linq;
using UnityEngine;
using System.IO;
using UnityEditor;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class EditorTool
    {
        public static string HighlightAsset(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("path"))
                {
                    return "错误：请输入正确的路径参数";
                }
                string path = argsJson["path"].ToString();
                string projectPath = Directory.GetParent(Application.dataPath).FullName;
                string absPath = Path.GetFullPath(Path.Combine(projectPath, path));
                if (!absPath.StartsWith(projectPath))
                {
                    return "不允许操作Unity目录之外的文件";
                }
                UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath(path);
                if (obj == null)
                {
                    return $"高亮失败：找不到指定路径的文件或文件夹 -> {path}。请检查文件是否存在。";
                }
                Selection.activeObject = obj;
                EditorGUIUtility.PingObject(obj);
                return $"成功高亮并选中资产: {path}";
            }
            catch(Exception e)
            {
                return $"高亮资产时发生内部错误: {e.Message}\n{e.StackTrace}";
            }
        }
    }
}
