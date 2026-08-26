using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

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
                    return Utility.Fail("Error: Missing required parameter 'controllerPath'.");
                if (string.IsNullOrEmpty(name))
                    return Utility.Fail("Error: Missing required parameter 'name' (sub-state machine name).");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"Error: Cannot find Animator Controller at -> {controllerPath}");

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
                    return Utility.Fail($"Error: Cannot find layer '{layerName}'. Available layers: {string.Join(", ", System.Array.ConvertAll(layers, l => l.name))}");

                AnimatorStateMachine parentSM = targetLayer.stateMachine;
                if (!string.IsNullOrEmpty(parentStateMachineName))
                {
                    parentSM = FindSubStateMachine(targetLayer.stateMachine, parentStateMachineName);
                    if (parentSM == null)
                        return Utility.Fail($"Error: Cannot find state machine '{parentStateMachineName}' in layer '{layerName}'.");
                }

                var existingSubSMs = parentSM.stateMachines;
                foreach (var sub in existingSubSMs)
                {
                    if (sub.stateMachine.name == name)
                        return Utility.Fail($"Error: A sub-state machine named '{name}' already exists in state machine '{parentSM.name}'.");
                }

                string confirmMessage = LocalizationManager.Tr("dialog_animator_add_subsm_msg") + "\n\n" +
                    LocalizationManager.TrFormat("dialog_animator_add_subsm_detail", controllerPath, layerName, parentSM.name, name);

                if (!string.IsNullOrEmpty(defaultStateName))
                    confirmMessage += LocalizationManager.TrFormat("dialog_animator_add_subsm_default", defaultStateName);

                bool confirmed = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_add_subsm_title"),
                    confirmMessage,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel"));

                if (!confirmed)
                    return Utility.Fail("User cancelled adding sub-state machine.");

                var newSubSM = parentSM.AddStateMachine(name, Vector3.zero);
                if (newSubSM == null)
                    return Utility.Fail($"Error: Failed to create sub-state machine '{name}'.");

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
                _toolEnvironment.NotifyAssetModified();

                string resultMsg = $"Successfully added sub-state machine!\n" +
                    $" Controller: {controllerPath}\n" +
                    $" Layer: {layerName}\n" +
                    $" Parent SM: {parentSM.name}\n" +
                    $" Sub-SM: {name}";

                if (!string.IsNullOrEmpty(defaultStateName))
                    resultMsg += $"\n Default state: {defaultStateName}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Internal error adding sub-state machine: {e.Message}\n{e.StackTrace}");
            }
        }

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
