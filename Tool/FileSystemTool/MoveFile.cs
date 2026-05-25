using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using System.IO;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string MoveFile(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                var originPath = argsJson["origin_path"].ToString();
                var targetPath = argsJson["target_path"].ToString();
                if (String.IsNullOrEmpty(originPath))
                {
                    return "请输入正确的原路径参数";
                }
                if (String.IsNullOrEmpty(targetPath))
                {
                    return "请输入正确的目标路径参数";
                }
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absOriginPath = Path.GetFullPath(Path.Combine(projectRoot, originPath));
                string absTargetPath = Path.GetFullPath(Path.Combine(projectRoot, targetPath));
                if (!absOriginPath.StartsWith(projectRoot))
                {
                    return "安全限制：不允许移动项目外部的文件！";
                }
                if (!absTargetPath.StartsWith(projectRoot))
                {
                    return "安全限制：移动目的地不能在项目外！";
                }
                if (!File.Exists(absOriginPath))
                {
                    return $"文件：{originPath}不存在！";
                }
                if (File.Exists(absTargetPath))
                {
                    return $"目标地点已存在文件：{targetPath}";
                }
                AssetDatabase.MoveAsset(originPath,targetPath);
                LLMEditorAssistant.pendingAssetRefresh = true;
                return "文件移动成功";
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}