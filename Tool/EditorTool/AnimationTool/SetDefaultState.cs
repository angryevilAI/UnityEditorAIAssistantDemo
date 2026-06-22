using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetDefaultState(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string stateMachineName = argsJson["stateMachineName"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("错误：缺少必填参数 controllerPath。");
                if (string.IsNullOrEmpty(stateName))
                    return Utility.Fail("错误：缺少必填参数 stateName。");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                // 加载 Controller
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"错误：找不到指定路径的 Animator Controller -> {controllerPath}");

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

                // 查找目标状态机
                AnimatorStateMachine targetSM = targetLayer.stateMachine;
                string smDisplayName = $"主状态机（{targetSM.name}）";
                if (!string.IsNullOrEmpty(stateMachineName))
                {
                    targetSM = FindSubStateMachine(targetLayer.stateMachine, stateMachineName);
                    if (targetSM == null)
                        return Utility.Fail($"错误：在层 '{layerName}' 中找不到名为 '{stateMachineName}' 的状态机。");
                    smDisplayName = $"子状态机（{targetSM.name}）";
                }

                // 查找目标状态
                AnimatorState targetState = null;
                var allStates = targetSM.states;
                foreach (var s in allStates)
                {
                    if (s.state.name == stateName)
                    {
                        targetState = s.state;
                        break;
                    }
                }

                if (targetState == null)
                    return Utility.Fail($"错误：在状态机 '{targetSM.name}' 中找不到名为 '{stateName}' 的状态。");

                // 如果已经是默认状态，就不需要修改了
                if (targetSM.defaultState == targetState)
                    return Utility.Success($"状态 '{stateName}' 已经是 '{targetSM.name}' 的默认状态，无需修改。");

                string oldDefault = targetSM.defaultState?.name ?? "无";

                // 弹出确认对话框
                string confirmMessage = $"确定要设置默认状态吗？\n\n" +
                    $"Controller：{controllerPath}\n" +
                    $"层：{layerName}\n" +
                    $"目标：{smDisplayName}\n" +
                    $"原默认状态：{oldDefault}\n" +
                    $"新默认状态：{stateName}";

                bool confirmed = Utility.ShowConfirmDialog(
                    "设置默认状态",
                    confirmMessage,
                    "确定设置",
                    "取消");

                if (!confirmed)
                    return Utility.Success("用户已取消设置默认状态。");

                // 设置默认状态
                targetSM.defaultState = targetState;

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();

                string resultMsg = $"✅ 成功设置默认状态！\n" +
                    $"• Controller：{controllerPath}\n" +
                    $"• 层：{layerName}\n" +
                    $"• 目标：{smDisplayName}\n" +
                    $"• 原默认状态：{oldDefault}\n" +
                    $"• 新默认状态：{stateName}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"设置默认状态时发生内部错误: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
