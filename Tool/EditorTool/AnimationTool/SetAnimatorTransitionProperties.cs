using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetAnimatorTransitionProperties(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();
                string fromState = argsJson["fromState"]?.ToString();
                string toState = argsJson["toState"]?.ToString();
                string toStateMachine = argsJson["toStateMachine"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(fromState))
                    return Utility.Fail("错误：缺少必填参数。");

                bool hasToState = !string.IsNullOrEmpty(toState);
                bool hasToStateMachine = !string.IsNullOrEmpty(toStateMachine);
                if (!hasToState && !hasToStateMachine)
                    return Utility.Fail("错误：必须指定 toState 或 toStateMachine。");

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"找不到层 '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("找不到状态机");

                AnimatorState state = null;
                foreach (var s in sm.states) { if (s.state.name == fromState) { state = s.state; break; } }
                if (state == null) return Utility.Fail($"在 '{sm.name}' 中找不到状态 '{fromState}'");

                // 构建目标描述（用于匹配和显示）
                string targetDesc = hasToStateMachine ? $"子状态机({toStateMachine})" : $"状态({toState})";

                AnimatorStateTransition targetTransition = null;
                foreach (var t in state.transitions)
                {
                    if (hasToStateMachine && t.destinationStateMachine != null && t.destinationStateMachine.name == toStateMachine)
                    { targetTransition = t; break; }
                    if (hasToState && !hasToStateMachine)
                    {
                        bool isExit = toState == "(Exit)";
                        if (isExit && t.destinationState == null && t.destinationStateMachine == null)
                        { targetTransition = t; break; }
                        if (!isExit && t.destinationState != null && t.destinationState.name == toState)
                        { targetTransition = t; break; }
                    }
                }

                if (targetTransition == null)
                    return Utility.Fail($"在状态 '{fromState}' 中找不到目标为 {targetDesc} 的过渡。");

                string changes = "";
                if (argsJson["hasExitTime"] != null) { bool v = (bool)argsJson["hasExitTime"]; changes += $"\n  hasExitTime: {targetTransition.hasExitTime} -> {v}"; targetTransition.hasExitTime = v; }
                if (argsJson["exitTime"] != null) { float v = (float)argsJson["exitTime"]; changes += $"\n  exitTime: {targetTransition.exitTime} -> {v}"; targetTransition.exitTime = v; }
                if (argsJson["duration"] != null) { float v = (float)argsJson["duration"]; changes += $"\n  duration: {targetTransition.duration} -> {v}"; targetTransition.duration = v; targetTransition.hasFixedDuration = true; }

                // 替换条件
                if (argsJson["conditions"] != null && argsJson["conditions"].Type == JTokenType.Array)
                {
                    var conditions = (JArray)argsJson["conditions"];
                    var serialized = new SerializedObject(targetTransition);
                    var conditionsProp = serialized.FindProperty("m_Conditions");
                    if (conditionsProp != null)
                    {
                        conditionsProp.ClearArray();
                        foreach (var cond in conditions)
                        {
                            string paramName = cond["parameter"]?.ToString() ?? "";
                            string modeStr = cond["mode"]?.ToString() ?? "";
                            float threshold = cond["threshold"] != null ? (float)cond["threshold"] : 0f;

                            int modeValue = 0;
                            switch (modeStr)
                            {
                                case "Greater": modeValue = 1; break;
                                case "Less": modeValue = 2; break;
                                case "Equals": modeValue = 6; break;
                                case "NotEqual": modeValue = 7; break;
                                case "If": modeValue = 3; break;
                                case "IfNot": modeValue = 4; break;
                            }

                            conditionsProp.InsertArrayElementAtIndex(conditionsProp.arraySize);
                            var elem = conditionsProp.GetArrayElementAtIndex(conditionsProp.arraySize - 1);
                            var condMode = elem.FindPropertyRelative("m_ConditionMode");
                            var condEvent = elem.FindPropertyRelative("m_ConditionEvent");
                            var condThreshold = elem.FindPropertyRelative("m_EventTreshold");

                            if (condMode != null) condMode.intValue = modeValue;
                            if (condEvent != null) condEvent.stringValue = paramName;
                            if (condThreshold != null) condThreshold.floatValue = threshold;
                        }
                        serialized.ApplyModifiedProperties();
                        changes += $"\n  条件: 替换为 {conditions.Count} 条";
                    }
                }

                if (string.IsNullOrEmpty(changes))
                    return Utility.Fail("未指定要修改的属性。");

                if (!Utility.ShowConfirmDialog("修改过渡属性", $"确定修改 '{fromState}' -> {targetDesc} 的过渡？\n{changes}", "确定", "取消"))
                    return Utility.Success("已取消。");

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已修改过渡属性:{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"修改过渡属性时出错: {e.Message}"); }
        }
    }
}
