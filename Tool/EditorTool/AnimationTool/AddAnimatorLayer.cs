using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string AddAnimatorLayer(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString();
                float weight = argsJson["weight"] != null ? (float)argsJson["weight"] : 1f;
                string avatarMaskPath = argsJson["avatarMaskPath"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("错误：缺少必填参数 controllerPath。");
                if (string.IsNullOrEmpty(layerName))
                    return Utility.Fail("错误：缺少必填参数 layerName。");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                // 加载 Controller
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"错误：找不到指定路径的 Animator Controller -> {controllerPath}");

                // 检查是否已存在同名图层
                var layers = controller.layers;
                foreach (var l in layers)
                {
                    if (l.name == layerName)
                        return Utility.Fail($"错误：Controller 中已存在名为 '{layerName}' 的图层。");
                }

                // 加载 Avatar Mask（如果指定）
                AvatarMask avatarMask = null;
                if (!string.IsNullOrEmpty(avatarMaskPath))
                {
                    avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(avatarMaskPath);
                    if (avatarMask == null)
                        return Utility.Fail($"错误：找不到指定路径的 Avatar Mask -> {avatarMaskPath}");
                }

                // 弹出确认对话框
                string confirmMessage = $"确定要添加图层吗？\n\n" +
                    $"Controller：{controllerPath}\n" +
                    $"图层名称：{layerName}\n" +
                    $"权重：{weight}\n" +
                    $"遮罩：{avatarMask?.name ?? "无"}";

                bool confirmed = Utility.ShowConfirmDialog(
                    "添加图层",
                    confirmMessage,
                    "确定添加",
                    "取消");

                if (!confirmed)
                    return Utility.Success("用户已取消添加图层。");

                // 创建新图层
                var newLayer = new AnimatorControllerLayer
                {
                    name = layerName,
                    stateMachine = new AnimatorStateMachine(),
                    defaultWeight = weight,
                    avatarMask = avatarMask,
                    blendingMode = AnimatorLayerBlendingMode.Override,
                    iKPass = false,
                    syncedLayerIndex = -1
                };
                newLayer.stateMachine.name = layerName;

                // 将状态机注册到 Controller 的 Asset 中，确保序列化正确
                if (AssetDatabase.GetAssetPath(newLayer.stateMachine) != controllerPath)
                {
                    AssetDatabase.AddObjectToAsset(newLayer.stateMachine, controller);
                }

                controller.AddLayer(newLayer);

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();

                string resultMsg = $"✅ 成功添加图层！\n" +
                    $"• Controller：{controllerPath}\n" +
                    $"• 图层名称：{layerName}\n" +
                    $"• 权重：{weight}\n" +
                    $"• 遮罩：{avatarMask?.name ?? "无"}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"添加图层时发生内部错误: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
