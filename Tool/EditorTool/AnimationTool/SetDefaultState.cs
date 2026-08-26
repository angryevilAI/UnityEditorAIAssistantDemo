using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetDefaultState(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string stateMachineName = argsJson["stateMachineName"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("Error: Missing required parameter 'controllerPath'.");
                if (string.IsNullOrEmpty(stateName))
                    return Utility.Fail("Error: Missing required parameter 'stateName'.");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"Error: Cannot find Animator Controller at -> {controllerPath}");

                AnimatorControllerLayer targetLayer = null;
                var layers = controller.layers;
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i].name == layerName)
                    {
                        targetLayer = layers[i];
                        break;
                    }
                }

                if (targetLayer == null)
                    return Utility.Fail($"Error: Cannot find layer '{layerName}'. Available layers: {string.Join(", ", System.Array.ConvertAll(layers, l => l.name))}");

                AnimatorStateMachine targetSM = targetLayer.stateMachine;
                string smDisplayName = LocalizationManager.TrFormat("sm_main", targetSM.name);
                if (!string.IsNullOrEmpty(stateMachineName))
                {
                    targetSM = FindSubStateMachine(targetLayer.stateMachine, stateMachineName);
                    if (targetSM == null)
                        return Utility.Fail($"Error: Cannot find state machine '{stateMachineName}' in layer '{layerName}'.");
                    smDisplayName = LocalizationManager.TrFormat("sm_sub", targetSM.name);
                }

                AnimatorState targetState = null;
                var allStates = targetSM.states;
                foreach (var s in allStates)
                {
                    if (s.state.name == stateName)
                    {
                        targetState = s.state;
                        break;
                    }
                }

                if (targetState == null)
                    return Utility.Fail($"Error: Cannot find state '{stateName}' in state machine '{targetSM.name}'.");

                if (targetSM.defaultState == targetState)
                    return Utility.Success($"State '{stateName}' is already the default state of '{targetSM.name}', no changes needed.");

                string oldDefault = targetSM.defaultState?.name ?? LocalizationManager.Tr("state_none");

                string confirmMessage = LocalizationManager.Tr("dialog_animator_set_default_msg") + "\n\n" +
                    LocalizationManager.TrFormat("dialog_animator_set_default_detail", controllerPath, layerName, smDisplayName, oldDefault, stateName);

                bool confirmed = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_set_default_title"),
                    confirmMessage,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel"));

                if (!confirmed)
                    return Utility.Fail("User cancelled setting default state.");

                targetSM.defaultState = targetState;

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();

                string resultMsg = $"Successfully set default state!\n" +
                    $" Controller: {controllerPath}\n" +
                    $" Layer: {layerName}\n" +
                    $" Target: {smDisplayName}\n" +
                    $" Old default: {oldDefault}\n" +
                    $" New default: {stateName}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Internal error setting default state: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
