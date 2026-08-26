using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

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
                    return Utility.Fail("Error: Missing required parameters.");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"Cannot find layer '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("Cannot find state machine");

                if (nodeType == "State")
                {
                    AnimatorState state = null;
                    foreach (var s in sm.states) { if (s.state.name == oldName) { state = s.state; break; } }
                    if (state == null) return Utility.Fail($"Cannot find state '{oldName}' in '{sm.name}'");

                    foreach (var s in sm.states) { if (s.state.name == newName) return Utility.Fail($"A state named '{newName}' already exists"); }

                    if (!Utility.ShowConfirmDialog(_toolEnvironment,
                        LocalizationManager.Tr("dialog_animator_rename_state_title"),
                        LocalizationManager.TrFormat("dialog_animator_rename_state_msg", oldName, newName),
                        LocalizationManager.Tr("btn_ok"),
                        LocalizationManager.Tr("btn_cancel")))
                        return Utility.Fail("User cancelled renaming the state.");

                    state.name = newName;
                }
                else if (nodeType == "SubStateMachine")
                {
                    AnimatorStateMachine targetSM = null;
                    foreach (var sub in sm.stateMachines) { if (sub.stateMachine.name == oldName) { targetSM = sub.stateMachine; break; } }
                    if (targetSM == null) return Utility.Fail($"Cannot find sub-state machine '{oldName}' in '{sm.name}'");

                    foreach (var sub in sm.stateMachines) { if (sub.stateMachine.name == newName) return Utility.Fail($"A sub-state machine named '{newName}' already exists"); }

                    if (!Utility.ShowConfirmDialog(_toolEnvironment,
                        LocalizationManager.Tr("dialog_animator_rename_subsm_title"),
                        LocalizationManager.TrFormat("dialog_animator_rename_subsm_msg", oldName, newName),
                        LocalizationManager.Tr("btn_ok"),
                        LocalizationManager.Tr("btn_cancel")))
                        return Utility.Fail("User cancelled renaming the sub-state machine.");

                    targetSM.name = newName;
                }
                else
                {
                    return Utility.Fail($"Unknown node type '{nodeType}', valid values: State, SubStateMachine");
                }

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Renamed {nodeType} '{oldName}' to '{newName}'");
            }
            catch (System.Exception e) { return Utility.Fail($"Error renaming: {e.Message}"); }
        }
    }
}
