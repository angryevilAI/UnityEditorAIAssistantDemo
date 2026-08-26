using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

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

                if (string.IsNullOrEmpty(controllerPath)) return Utility.Fail("Missing controllerPath");
                if (transitionType == "normal" && string.IsNullOrEmpty(fromState)) return Utility.Fail("normal type requires fromState");
                bool hasTo = !string.IsNullOrEmpty(toState) || !string.IsNullOrEmpty(toStateMachine);
                if (!hasTo) return Utility.Fail("Must specify toState or toStateMachine");

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"Cannot find layer '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("Cannot find state machine");

                string typeLabel = transitionType == "normal" ? "" : transitionType == "anyState" ? "Any State -> " : "Entry -> ";
                string targetDesc = !string.IsNullOrEmpty(toStateMachine) ? LocalizationManager.TrFormat("transition_target_subsm", toStateMachine) : LocalizationManager.TrFormat("transition_target_state", toState);

                bool found = false;

                if (transitionType == "normal")
                {
                    AnimatorState fromAnimState = null;
                    foreach (var s in sm.states) { if (s.state.name == fromState) { fromAnimState = s.state; break; } }
                    if (fromAnimState == null) return Utility.Fail($"Cannot find source state '{fromState}'");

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

                if (!found) return Utility.Fail("Cannot find matching transition.");

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_delete_transition_title"),
                    LocalizationManager.TrFormat("dialog_animator_delete_transition_msg", typeLabel, targetDesc),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled deleting the transition.");

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Deleted {typeLabel}{targetDesc} transition");
            }
            catch (System.Exception e) { return Utility.Fail($"Error deleting transition: {e.Message}"); }
        }
    }
}
