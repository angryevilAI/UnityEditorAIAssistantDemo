using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string AddAnimationToAnimator(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();
                string animationClipPath = argsJson["animationClipPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();
                float speed = argsJson["speed"] != null ? (float)argsJson["speed"] : 1f;

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("错误：缺少必填参数 controllerPath。");
                if (string.IsNullOrEmpty(stateName))
                    return Utility.Fail("错误：缺少必填参数 stateName。");
                if (string.IsNullOrEmpty(animationClipPath))
                    return Utility.Fail("错误：缺少必填参数 animationClipPath。");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                // 加载 Controller
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"错误：找不到指定路径的 Animator Controller -> {controllerPath}");

                // 加载动画剪辑
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animationClipPath);
                if (clip == null)
                    return Utility.Fail($"错误：找不到指定路径的 AnimationClip -> {animationClipPath}");

                // 查找目标层
                AnimatorControllerLayer targetLayer = null;
                var layers = controller.layers;
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i].name == layerName)
                    {
                        targetLayer = layers[i];
                        break;
                    }
                }

                if (targetLayer == null)
                    return Utility.Fail($"错误：找不到名为 '{layerName}' 的层。可用层: {string.Join(", ", System.Array.ConvertAll(layers, l => l.name))}");

                // 查找父状态机：不指定则用根状态机（主状态机），指定则递归查找子状态机
                AnimatorStateMachine parentSM = targetLayer.stateMachine;
                string parentSMDisplayName = parentSM.name;
                if (!string.IsNullOrEmpty(parentStateMachineName))
                {
                    parentSM = FindSubStateMachine(targetLayer.stateMachine, parentStateMachineName);
                    if (parentSM == null)
                        return Utility.Fail($"错误：在层 '{layerName}' 中找不到名为 '{parentStateMachineName}' 的状态机（已查找主状态机和所有子状态机）。");
                    parentSMDisplayName = parentSM.name;
                }

                // 检查是否已存在同名状态
                var existingStates = parentSM.states;
                foreach (var s in existingStates)
                {
                    if (s.state.name == stateName)
                        return Utility.Fail($"错误：在状态机 '{parentSM.name}' 中已存在名为 '{stateName}' 的状态。");
                }

                // 弹出确认对话框
                string targetDesc = string.IsNullOrEmpty(parentStateMachineName)
                    ? $"主状态机（{parentSMDisplayName}）"
                    : $"子状态机（{parentSMDisplayName}）";

                string confirmMessage = $"确定要添加动画状态吗？\n\n" +
                    $"Controller：{controllerPath}\n" +
                    $"层：{layerName}\n" +
                    $"目标：{targetDesc}\n" +
                    $"状态名称：{stateName}\n" +
                    $"动画剪辑：{animationClipPath}\n" +
                    $"播放速度：{speed}";

                bool confirmed = Utility.ShowConfirmDialog(
                    "添加动画状态",
                    confirmMessage,
                    "确定添加",
                    "取消");

                if (!confirmed)
                    return Utility.Success("用户已取消添加动画状态。");

                // 添加状态
                var newState = parentSM.AddState(stateName);
                newState.motion = clip;
                newState.speed = speed;

                // 如果父状态机还没有默认状态，设为默认
                if (parentSM.defaultState == null)
                    parentSM.defaultState = newState;

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();

                string resultMsg = $"✅ 成功添加动画状态！\n" +
                    $"• Controller：{controllerPath}\n" +
                    $"• 层：{layerName}\n" +
                    $"• 目标：{targetDesc}\n" +
                    $"• 状态名称：{stateName}\n" +
                    $"• 动画剪辑：{animationClipPath}\n" +
                    $"• 播放速度：{speed}";

                if (parentSM.defaultState == newState)
                    resultMsg += $"\n• （已设为该状态机的默认状态）";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"添加动画状态时发生内部错误: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
