using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string AddSubStateMachine(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();
                string name = argsJson["name"]?.ToString();
                string defaultStateName = argsJson["defaultStateName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("错误：缺少必填参数 controllerPath。");
                if (string.IsNullOrEmpty(name))
                    return Utility.Fail("错误：缺少必填参数 name（子状态机名称）。");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                // 加载 Controller
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"错误：找不到指定路径的 Animator Controller -> {controllerPath}");

                // 查找目标层
                AnimatorControllerLayer targetLayer = null;
                int layerIndex = -1;
                var layers = controller.layers;
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i].name == layerName)
                    {
                        targetLayer = layers[i];
                        layerIndex = i;
                        break;
                    }
                }

                if (targetLayer == null)
                    return Utility.Fail($"错误：找不到名为 '{layerName}' 的层。可用层: {string.Join(", ", System.Array.ConvertAll(layers, l => l.name))}");

                // 查找父状态机
                AnimatorStateMachine parentSM = targetLayer.stateMachine;
                if (!string.IsNullOrEmpty(parentStateMachineName))
                {
                    parentSM = FindSubStateMachine(targetLayer.stateMachine, parentStateMachineName);
                    if (parentSM == null)
                        return Utility.Fail($"错误：在层 '{layerName}' 中找不到名为 '{parentStateMachineName}' 的状态机。");
                }

                // 检查是否已存在同名子状态机
                var existingSubSMs = parentSM.stateMachines;
                foreach (var sub in existingSubSMs)
                {
                    if (sub.stateMachine.name == name)
                        return Utility.Fail($"错误：在状态机 '{parentSM.name}' 中已存在名为 '{name}' 的子状态机。");
                }

                // 弹出确认对话框
                string confirmMessage = $"确定要在以下位置添加子状态机吗？\n\n" +
                    $"Controller：{controllerPath}\n" +
                    $"层：{layerName}\n" +
                    $"父状态机：{parentSM.name}\n" +
                    $"子状态机名称：{name}";

                if (!string.IsNullOrEmpty(defaultStateName))
                    confirmMessage += $"\n默认状态：{defaultStateName}";

                bool confirmed = Utility.ShowConfirmDialog(
                    "添加子状态机",
                    confirmMessage,
                    "确定",
                    "取消");

                if (!confirmed)
                    return Utility.Success("用户已取消添加子状态机。");

                // 创建子状态机
                var newSubSM = parentSM.AddStateMachine(name, Vector3.zero);
                if (newSubSM == null)
                    return Utility.Fail($"错误：创建子状态机 '{name}' 失败。");

                // 设置默认状态（如果指定）
                if (!string.IsNullOrEmpty(defaultStateName))
                {
                    var states = newSubSM.states;
                    foreach (var state in states)
                    {
                        if (state.state.name == defaultStateName)
                        {
                            newSubSM.defaultState = state.state;
                            break;
                        }
                    }
                }

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();

                string resultMsg = $"成功添加子状态机！\n" +
                    $"• Controller：{controllerPath}\n" +
                    $"• 层：{layerName}\n" +
                    $"• 父状态机：{parentSM.name}\n" +
                    $"• 子状态机：{name}";

                if (!string.IsNullOrEmpty(defaultStateName))
                    resultMsg += $"\n• 默认状态：{defaultStateName}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"添加子状态机时发生内部错误: {e.Message}\n{e.StackTrace}");
            }
        }

        /// <summary>
        /// 递归查找子状态机
        /// </summary>
        private AnimatorStateMachine FindSubStateMachine(AnimatorStateMachine root, string name)
        {
            if (root.name == name)
                return root;

            foreach (var sub in root.stateMachines)
            {
                var result = FindSubStateMachine(sub.stateMachine, name);
                if (result != null)
                    return result;
            }

            return null;
        }
    }
}
