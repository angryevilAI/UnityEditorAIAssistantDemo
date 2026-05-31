using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using System.IO;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class FileSystemTool
    {
        public static string MoveDirectory(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                var originPath = argsJson.Value<string>("origin_path");
                var targetPath = argsJson.Value<string>("target_path");

                if (string.IsNullOrEmpty(originPath)) return "请输入正确的原始文件夹路径参数";
                if (string.IsNullOrEmpty(targetPath)) return "请输入正确的目标文件夹路径参数";

                // 统一路径斜杠
                originPath = originPath.Replace("\\", "/");
                targetPath = targetPath.Replace("\\", "/");

                string projectRoot = Directory.GetParent(Application.dataPath).FullName.Replace("\\", "/");
                string absOriginPath = Path.GetFullPath(Path.Combine(projectRoot, originPath)).Replace("\\", "/");
                string absTargetPath = Path.GetFullPath(Path.Combine(projectRoot, targetPath)).Replace("\\", "/");

                // 安全验证
                if (!absOriginPath.StartsWith(projectRoot)) return "安全限制：不允许操作项目外部的文件夹！";
                if (!absTargetPath.StartsWith(projectRoot)) return "安全限制：移动目的地不能在项目外！";

                // 【核心差异 1】：这里检查的是 Directory 而不是 File
                if (!Directory.Exists(absOriginPath)) return $"文件夹：{originPath} 不存在！";
                if (Directory.Exists(absTargetPath)) return $"目标地点已存在同名文件夹：{targetPath}";
                if (File.Exists(absTargetPath)) return $"目标路径被一个同名文件占用，无法移动文件夹：{targetPath}";

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    $"AI 助手请求移动文件夹: '{absOriginPath}'\n到:'{absTargetPath}'\n\n允许执行吗",
                    "确定",
                    "取消"
                );
                if (confirm)
                {
                    // 确保目标路径的“父目录”存在
                    string targetParentDirectory = Path.GetDirectoryName(absTargetPath);
                    if (!Directory.Exists(targetParentDirectory))
                    {
                        Directory.CreateDirectory(targetParentDirectory);
                    }

                    // 区分是 Unity 资产目录还是普通目录
                    if (originPath.StartsWith("Assets/") || originPath.StartsWith("Packages/"))
                    {
                        // 使用 Unity API 移动文件夹，自动处理所有内部的 .meta 关联
                        string errorMsg = AssetDatabase.MoveAsset(originPath, targetPath);
                        if (!string.IsNullOrEmpty(errorMsg))
                        {
                            return $"文件夹移动失败: {errorMsg}";
                        }
                        LLMEditorAssistant.pendingAssetRefresh = true;
                    }
                    else
                    {
                        // 【核心差异 2】：底层 IO 移动使用 Directory.Move
                        Directory.Move(absOriginPath, absTargetPath);
                    }
                    return $"文件夹移动成功: {originPath} -> {targetPath}";
                }
                else
                {
                    return "用户拒绝了移动文件夹操作";
                }
            }
            catch (Exception e)
            {
                return $"发生错误:{e.Message}";
            }
        }
    }
}