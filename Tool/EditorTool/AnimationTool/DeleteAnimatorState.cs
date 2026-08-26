using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string DeleteAnimatorState(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(stateName))
                    return Utility.Fail("Error: Missing required parameters.");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"Cannot find layer '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("Cannot find state machine");

                AnimatorState targetState = null;
                foreach (var s in sm.states) { if (s.state.name == stateName) { targetState = s.state; break; } }
                if (targetState == null) return Utility.Fail($"Cannot find state '{stateName}' in '{sm.name}'");

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_delete_state_title"),
                    LocalizationManager.TrFormat("dialog_animator_delete_state_msg", stateName, controllerPath, layerName, sm.name),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled deleting the state.");

                sm.RemoveState(targetState);
                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Deleted state '{stateName}'");
            }
            catch (System.Exception e) { return Utility.Fail($"Error deleting state: {e.Message}"); }
        }
    }
}
