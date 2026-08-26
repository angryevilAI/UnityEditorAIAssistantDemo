using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string DeleteSubStateMachine(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string name = argsJson["name"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(name))
                    return Utility.Fail("Error: Missing required parameters.");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"Cannot find layer '{layerName}'");

                var parentSM = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (parentSM == null) return Utility.Fail($"Cannot find parent state machine");

                AnimatorStateMachine targetSM = null;
                foreach (var sub in parentSM.stateMachines) { if (sub.stateMachine.name == name) { targetSM = sub.stateMachine; break; } }
                if (targetSM == null) return Utility.Fail($"Cannot find sub-state machine '{name}' in '{parentSM.name}'");

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_delete_subsm_title"),
                    LocalizationManager.TrFormat("dialog_animator_delete_subsm_msg", name, controllerPath, layerName, parentSM.name),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled deleting the sub-state machine.");

                parentSM.RemoveStateMachine(targetSM);
                Object.DestroyImmediate(targetSM, true);
                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Deleted sub-state machine '{name}'");
            }
            catch (System.Exception e) { return Utility.Fail($"Error deleting sub-state machine: {e.Message}"); }
        }
    }
}
