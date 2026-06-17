using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.IO;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        /// <summary>
        /// 重命名指定资产（文件或文件夹）。
        /// 使用 AssetDatabase.RenameAsset 实现。
        /// </summary>
        public string RenameAsset(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                if (!argsJson.ContainsKey("path") || !argsJson.ContainsKey("new_name"))
                    return Utility.Fail("请提供 path（资产路径）和 new_name（新名称）参数");

                string assetPath = argsJson["path"].ToString().Replace("\\", "/");
                string newName = argsJson["new_name"].ToString();

                if (string.IsNullOrEmpty(assetPath))
                    return Utility.Fail("资产路径不能为空");

                if (string.IsNullOrEmpty(newName))
                    return Utility.Fail("新名称不能为空");

                // 安全检查：路径必须在项目内
                if (!Utility.IsPathInProject(assetPath))
                    return Utility.Fail("不允许操作项目外部的文件");

                // 检查资产是否存在
                UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath(assetPath);
                if (obj == null)
                    return Utility.Fail($"找不到指定资产: {assetPath}");

                // 检查新名称是否包含非法字符
                if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    return Utility.Fail("新名称包含非法字符");

                // 确认对话框
                string assetType = AssetDatabase.IsValidFolder(assetPath) ? "文件夹" : "文件";
                string oldName = Path.GetFileName(assetPath);
                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认 - 重命名资产",
                    $"AI 助手请求重命名{assetType}:\n\n" +
                    $"  原名称: {oldName}\n" +
                    $"  新名称: {newName}\n\n" +
                    $"路径: {assetPath}\n\n" +
                    "确定要重命名吗？",
                    "确定",
                    "取消"
                );

                if (!confirm)
                    return Utility.Fail("用户取消了重命名操作");

                // 执行重命名
                string error = AssetDatabase.RenameAsset(assetPath, newName);

                if (!string.IsNullOrEmpty(error))
                    return Utility.Fail($"重命名失败: {error}");

                // 获取新路径
                string parentDir = Path.GetDirectoryName(assetPath).Replace("\\", "/");
                string extension = Path.GetExtension(assetPath);
                string newPath = $"{parentDir}/{newName}{extension}";

                AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"成功重命名{assetType}: {oldName} -> {newName} (新路径: {newPath})");
            }
            catch (Exception e)
            {
                return Utility.Fail($"重命名资产时发生错误: {e.Message}");
            }
        }
    }
}
