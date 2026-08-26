using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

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
                    return Utility.Fail("Error: Missing required parameters.");

                bool hasToState = !string.IsNullOrEmpty(toState);
                bool hasToStateMachine = !string.IsNullOrEmpty(toStateMachine);
                if (!hasToState && !hasToStateMachine)
                    return Utility.Fail("Error: Must specify toState or toStateMachine.");

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"Cannot find layer '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("Cannot find state machine");

                AnimatorState state = null;
                foreach (var s in sm.states) { if (s.state.name == fromState) { state = s.state; break; } }
                if (state == null) return Utility.Fail($"Cannot find state '{fromState}' in '{sm.name}'");

                string targetDesc = hasToStateMachine ? LocalizationManager.TrFormat("transition_target_subsm", toStateMachine) : LocalizationManager.TrFormat("transition_target_state", toState);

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
                    return Utility.Fail($"Cannot find transition from '{fromState}' to {targetDesc}.");

                string changes = "";
                if (argsJson["hasExitTime"] != null) { bool v = (bool)argsJson["hasExitTime"]; changes += $"\n  hasExitTime: {targetTransition.hasExitTime} -> {v}"; targetTransition.hasExitTime = v; }
                if (argsJson["exitTime"] != null) { float v = (float)argsJson["exitTime"]; changes += $"\n  exitTime: {targetTransition.exitTime} -> {v}"; targetTransition.exitTime = v; }
                if (argsJson["duration"] != null) { float v = (float)argsJson["duration"]; changes += $"\n  duration: {targetTransition.duration} -> {v}"; targetTransition.duration = v; targetTransition.hasFixedDuration = true; }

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
                        changes += $"\n  Conditions: replaced with {conditions.Count} condition(s)";
                    }
                }

                if (string.IsNullOrEmpty(changes))
                    return Utility.Fail("No properties specified to modify.");

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_set_transition_props_title"),
                    LocalizationManager.TrFormat("dialog_animator_set_transition_props_msg", fromState, targetDesc) + "\n" + changes,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled modifying the transition properties.");

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Modified transition properties:{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"Error modifying transition properties: {e.Message}"); }
        }
    }
}
