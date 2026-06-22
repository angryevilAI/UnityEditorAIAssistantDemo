using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string DeleteAnimatorTransition(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string transitionType = argsJson["transitionType"]?.ToString() ?? "normal";
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();
                string fromState = argsJson["fromState"]?.ToString();
                string toState = argsJson["toState"]?.ToString();
                string toStateMachine = argsJson["toStateMachine"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath)) return Utility.Fail("缺少 controllerPath");
                if (transitionType == "normal" && string.IsNullOrEmpty(fromState)) return Utility.Fail("normal 类型需要 fromState");
                bool hasTo = !string.IsNullOrEmpty(toState) || !string.IsNullOrEmpty(toStateMachine);
                if (!hasTo) return Utility.Fail("必须指定 toState 或 toStateMachine");

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"找不到层 '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("找不到状态机");

                string typeLabel = transitionType == "normal" ? "" : transitionType == "anyState" ? "Any State -> " : "Entry -> ";
                string targetDesc = !string.IsNullOrEmpty(toStateMachine) ? $"子状态机({toStateMachine})" : $"状态({toState})";

                bool found = false;

                if (transitionType == "normal")
                {
                    AnimatorState fromAnimState = null;
                    foreach (var s in sm.states) { if (s.state.name == fromState) { fromAnimState = s.state; break; } }
                    if (fromAnimState == null) return Utility.Fail($"找不到起始状态 '{fromState}'");

                    var list = new List<AnimatorStateTransition>(fromAnimState.transitions);
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        var t = list[i];
                        if (!string.IsNullOrEmpty(toStateMachine) && t.destinationStateMachine != null && t.destinationStateMachine.name == toStateMachine)
                        { list.RemoveAt(i); found = true; break; }
                        if (!string.IsNullOrEmpty(toState) && !string.IsNullOrEmpty(toStateMachine) == false)
                        {
                            bool isExit = toState == "(Exit)";
                            if (isExit && t.destinationState == null && t.destinationStateMachine == null) { list.RemoveAt(i); found = true; break; }
                            if (!isExit && t.destinationState != null && t.destinationState.name == toState) { list.RemoveAt(i); found = true; break; }
                        }
                    }
                    if (found) fromAnimState.transitions = list.ToArray();
                }
                else if (transitionType == "anyState")
                {
                    var list = new List<AnimatorStateTransition>(sm.anyStateTransitions);
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        var t = list[i];
                        if (!string.IsNullOrEmpty(toStateMachine) && t.destinationStateMachine != null && t.destinationStateMachine.name == toStateMachine)
                        { list.RemoveAt(i); found = true; break; }
                        if (!string.IsNullOrEmpty(toState) && !string.IsNullOrEmpty(toStateMachine) == false)
                        {
                            bool isExit = toState == "(Exit)";
                            if (isExit && t.destinationState == null && t.destinationStateMachine == null) { list.RemoveAt(i); found = true; break; }
                            if (!isExit && t.destinationState != null && t.destinationState.name == toState) { list.RemoveAt(i); found = true; break; }
                        }
                    }
                    if (found) sm.anyStateTransitions = list.ToArray();
                }
                else if (transitionType == "entry")
                {
                    var list = new List<AnimatorTransition>(sm.entryTransitions);
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        var t = list[i];
                        if (!string.IsNullOrEmpty(toStateMachine) && t.destinationStateMachine != null && t.destinationStateMachine.name == toStateMachine)
                        { list.RemoveAt(i); found = true; break; }
                        if (!string.IsNullOrEmpty(toState) && !string.IsNullOrEmpty(toStateMachine) == false)
                        {
                            if (t.destinationState != null && t.destinationState.name == toState) { list.RemoveAt(i); found = true; break; }
                        }
                    }
                    if (found) sm.entryTransitions = list.ToArray();
                }

                if (!found) return Utility.Fail("找不到匹配的过渡。");

                if (!Utility.ShowConfirmDialog("删除过渡", $"确定删除 {typeLabel}{targetDesc} 的过渡？", "确定删除", "取消"))
                    return Utility.Success("已取消。");

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已删除 {typeLabel}{targetDesc} 的过渡");
            }
            catch (System.Exception e) { return Utility.Fail($"删除过渡时出错: {e.Message}"); }
        }
    }
}
