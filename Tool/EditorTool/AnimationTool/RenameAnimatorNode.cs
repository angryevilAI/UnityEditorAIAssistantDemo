using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string RenameAnimatorNode(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();
                string nodeType = argsJson["nodeType"]?.ToString();
                string oldName = argsJson["oldName"]?.ToString();
                string newName = argsJson["newName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(nodeType) || string.IsNullOrEmpty(oldName) || string.IsNullOrEmpty(newName))
                    return Utility.Fail("错误：缺少必填参数。");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"找不到层 '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("找不到状态机");

                if (nodeType == "State")
                {
                    AnimatorState state = null;
                    foreach (var s in sm.states) { if (s.state.name == oldName) { state = s.state; break; } }
                    if (state == null) return Utility.Fail($"在 '{sm.name}' 中找不到状态 '{oldName}'");

                    foreach (var s in sm.states) { if (s.state.name == newName) return Utility.Fail($"已存在名为 '{newName}' 的状态"); }

                    if (!Utility.ShowConfirmDialog("重命名状态", $"确定将状态 '{oldName}' 重命名为 '{newName}'？", "确定", "取消"))
                        return Utility.Success("已取消。");

                    state.name = newName;
                }
                else if (nodeType == "SubStateMachine")
                {
                    AnimatorStateMachine targetSM = null;
                    foreach (var sub in sm.stateMachines) { if (sub.stateMachine.name == oldName) { targetSM = sub.stateMachine; break; } }
                    if (targetSM == null) return Utility.Fail($"在 '{sm.name}' 中找不到子状态机 '{oldName}'");

                    foreach (var sub in sm.stateMachines) { if (sub.stateMachine.name == newName) return Utility.Fail($"已存在名为 '{newName}' 的子状态机"); }

                    if (!Utility.ShowConfirmDialog("重命名子状态机", $"确定将子状态机 '{oldName}' 重命名为 '{newName}'？", "确定", "取消"))
                        return Utility.Success("已取消。");

                    targetSM.name = newName;
                }
                else
                {
                    return Utility.Fail($"未知节点类型 '{nodeType}'，可选值: State, SubStateMachine");
                }

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已将 {nodeType} '{oldName}' 重命名为 '{newName}'");
            }
            catch (System.Exception e) { return Utility.Fail($"重命名时出错: {e.Message}"); }
        }
    }
}
