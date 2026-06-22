using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string CreateAnimatorController(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string savePath = argsJson["savePath"]?.ToString();

                if (string.IsNullOrEmpty(savePath))
                    return Utility.Fail("错误：缺少必填参数 savePath（Controller 保存路径）。");

                // 确保保存路径以 .controller 结尾
                if (!savePath.EndsWith(".controller"))
                    savePath += ".controller";

                // 检查目标目录是否合法
                string saveDir = Path.GetDirectoryName(savePath.Replace('/', '\\'));
                if (!Utility.IsPathInProject(saveDir))
                    return Utility.Fail("错误：保存路径不在 Unity 项目目录内。");

                // 确保目标文件夹存在
                string saveDirFull = Utility.GetSafeAbsolutePath(saveDir);
                if (!Directory.Exists(saveDirFull))
                {
                    Directory.CreateDirectory(saveDirFull);
                    AssetTool.AssetModificationTracker.MarkAssetModified();
                }

                // 检查是否已存在同名 Controller
                bool fileExists = File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, savePath));
                if (fileExists)
                    return Utility.Fail($"错误：路径 '{savePath}' 已存在同名文件，请更换路径或删除原文件。");

                // 弹出确认对话框
                bool confirmed = Utility.ShowConfirmDialog(
                    "创建 Animator Controller",
                    $"确定要在以下路径创建 Animator Controller 吗？\n\n路径：{savePath}",
                    "确定",
                    "取消");

                if (!confirmed)
                    return Utility.Success("用户已取消创建 Animator Controller。");

                // 创建空的 Animator Controller
                var controller = AnimatorController.CreateAnimatorControllerAtPath(savePath);
                if (controller == null)
                    return Utility.Fail($"错误：创建 Animator Controller 失败，路径 -> {savePath}");

                // 标记 Controller 为脏数据并通知 Unity 刷新资产
                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();

                string resultMsg = $" 成功创建 Animator Controller！\n" +
                    $"• 保存路径：{savePath}\n" +
                    $"• 包含一个默认的 Base Layer 状态机";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"创建 Animator Controller 时发生内部错误: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
