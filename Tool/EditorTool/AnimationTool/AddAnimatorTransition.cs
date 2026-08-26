using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string AddAnimatorTransition(string args)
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
                float duration = argsJson["duration"] != null ? (float)argsJson["duration"] : 0.25f;

                if (string.IsNullOrEmpty(controllerPath)) return Utility.Fail("Missing controllerPath");
                bool hasTo = !string.IsNullOrEmpty(toState) || !string.IsNullOrEmpty(toStateMachine);
                if (!hasTo) return Utility.Fail("Must specify toState or toStateMachine");
                if (transitionType == "normal" && string.IsNullOrEmpty(fromState)) return Utility.Fail("normal type requires fromState");

                bool isExit = toState == "(Exit)";

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"Cannot find layer '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("Cannot find state machine");

                string typeLabel = transitionType == "normal" ? "" : transitionType == "anyState" ? "Any State -> " : "Entry -> ";
                string targetDesc = !string.IsNullOrEmpty(toStateMachine) ? LocalizationManager.TrFormat("transition_target_subsm", toStateMachine) : (isExit ? "(Exit)" : LocalizationManager.TrFormat("transition_target_state", toState));

                AnimatorState destState = null;
                AnimatorStateMachine destSM = null;
                if (!string.IsNullOrEmpty(toStateMachine))
                {
                    destSM = FindSubStateMachine(layer.stateMachine, toStateMachine);
                    if (destSM == null) return Utility.Fail($"Cannot find sub-state machine '{toStateMachine}'");
                }
                else if (!isExit)
                {
                    foreach (var s in sm.states) { if (s.state.name == toState) { destState = s.state; break; } }
                    if (destState == null)
                        destState = FindStateInStateMachine(layer.stateMachine, toState);
                    if (destState == null)
                        return Utility.Fail($"Cannot find state '{toState}'");
                }

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_add_transition_title"),
                    LocalizationManager.TrFormat("dialog_animator_add_transition_msg", typeLabel, targetDesc),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled adding the transition.");

                if (transitionType == "normal")
                {
                    AnimatorState fromAnimState = null;
                    foreach (var s in sm.states) { if (s.state.name == fromState) { fromAnimState = s.state; break; } }
                    if (fromAnimState == null) return Utility.Fail($"Cannot find source state '{fromState}'");

                    AnimatorStateTransition t;
                    if (destSM != null) t = fromAnimState.AddTransition(destSM);
                    else if (isExit) t = fromAnimState.AddExitTransition();
                    else t = fromAnimState.AddTransition(destState);

                    t.duration = duration; t.hasFixedDuration = true;
                    if (argsJson["hasExitTime"] != null) t.hasExitTime = (bool)argsJson["hasExitTime"];
                    if (argsJson["exitTime"] != null) t.exitTime = (float)argsJson["exitTime"];
                    AddConditions(t, argsJson["conditions"]);
                }
                else if (transitionType == "anyState")
                {
                    var t = destSM != null ? sm.AddAnyStateTransition(destSM) : sm.AddAnyStateTransition(destState);
                    t.duration = duration; t.hasFixedDuration = true;
                    AddConditions(t, argsJson["conditions"]);
                }
                else if (transitionType == "entry")
                {
                    if (destSM != null) sm.AddEntryTransition(destSM);
                    else
                    {
                        var t = sm.AddEntryTransition(destState);
                        AddEntryConditions(t, argsJson["conditions"]);
                    }
                }

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Added {typeLabel}{targetDesc} transition");
            }
            catch (System.Exception e) { return Utility.Fail($"Error adding transition: {e.Message}"); }
        }

        private AnimatorState FindStateInStateMachine(AnimatorStateMachine sm, string stateName)
        {
            foreach (var s in sm.states) { if (s.state.name == stateName) return s.state; }
            foreach (var sub in sm.stateMachines)
            {
                var result = FindStateInStateMachine(sub.stateMachine, stateName);
                if (result != null) return result;
            }
            return null;
        }

        private void AddConditions(AnimatorStateTransition t, JToken conditionsToken)
        {
            if (conditionsToken == null || conditionsToken.Type != JTokenType.Array) return;
            foreach (var cond in (JArray)conditionsToken)
            {
                string p = cond["parameter"]?.ToString() ?? "";
                string m = cond["mode"]?.ToString() ?? "";
                float th = cond["threshold"] != null ? (float)cond["threshold"] : 0f;
                var mode = GetConditionMode(m);
                if (mode == AnimatorConditionMode.If || mode == AnimatorConditionMode.IfNot)
                    t.AddCondition(mode, 0, p);
                else
                    t.AddCondition(mode, th, p);
            }
        }

        private void AddEntryConditions(AnimatorTransition t, JToken conditionsToken)
        {
            if (conditionsToken == null || conditionsToken.Type != JTokenType.Array) return;
            var serialized = new SerializedObject(t);
            var prop = serialized.FindProperty("m_Conditions");
            if (prop == null) return;
            prop.ClearArray();
            foreach (var cond in (JArray)conditionsToken)
            {
                string p = cond["parameter"]?.ToString() ?? "";
                string m = cond["mode"]?.ToString() ?? "";
                float th = cond["threshold"] != null ? (float)cond["threshold"] : 0f;
                int mv = GetConditionModeValue(m);
                prop.InsertArrayElementAtIndex(prop.arraySize);
                var elem = prop.GetArrayElementAtIndex(prop.arraySize - 1);
                var cm = elem.FindPropertyRelative("m_ConditionMode"); if (cm != null) cm.intValue = mv;
                var ce = elem.FindPropertyRelative("m_ConditionEvent"); if (ce != null) ce.stringValue = p;
                var ct = elem.FindPropertyRelative("m_EventTreshold"); if (ct != null) ct.floatValue = th;
            }
            serialized.ApplyModifiedProperties();
        }

        private AnimatorConditionMode GetConditionMode(string s)
        {
            switch (s) { case "Greater": return AnimatorConditionMode.Greater; case "Less": return AnimatorConditionMode.Less; case "Equals": return AnimatorConditionMode.Equals; case "NotEqual": return AnimatorConditionMode.NotEqual; case "If": return AnimatorConditionMode.If; case "IfNot": return AnimatorConditionMode.IfNot; default: return AnimatorConditionMode.If; }
        }

        private int GetConditionModeValue(string s)
        {
            switch (s) { case "Greater": return 1; case "Less": return 2; case "Equals": return 6; case "NotEqual": return 7; case "If": return 3; case "IfNot": return 4; default: return 0; }
        }
    }
}
