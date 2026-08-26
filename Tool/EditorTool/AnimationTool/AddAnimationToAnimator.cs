using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string AddAnimationToAnimator(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();
                string animationClipPath = argsJson["animationClipPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();
                float speed = argsJson["speed"] != null ? (float)argsJson["speed"] : 1f;

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("Error: Missing required parameter 'controllerPath'.");
                if (string.IsNullOrEmpty(stateName))
                    return Utility.Fail("Error: Missing required parameter 'stateName'.");
                if (string.IsNullOrEmpty(animationClipPath))
                    return Utility.Fail("Error: Missing required parameter 'animationClipPath'.");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"Error: Cannot find Animator Controller at -> {controllerPath}");

                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animationClipPath);
                if (clip == null)
                    return Utility.Fail($"Error: Cannot find AnimationClip at -> {animationClipPath}");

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

                AnimatorStateMachine parentSM = targetLayer.stateMachine;
                string parentSMDisplayName = parentSM.name;
                if (!string.IsNullOrEmpty(parentStateMachineName))
                {
                    parentSM = FindSubStateMachine(targetLayer.stateMachine, parentStateMachineName);
                    if (parentSM == null)
                        return Utility.Fail($"Error: Cannot find state machine '{parentStateMachineName}' in layer '{layerName}'.");
                    parentSMDisplayName = parentSM.name;
                }

                var existingStates = parentSM.states;
                foreach (var s in existingStates)
                {
                    if (s.state.name == stateName)
                        return Utility.Fail($"Error: A state named '{stateName}' already exists in state machine '{parentSM.name}'.");
                }

                string targetDesc = string.IsNullOrEmpty(parentStateMachineName)
                    ? LocalizationManager.TrFormat("sm_main", parentSMDisplayName)
                    : LocalizationManager.TrFormat("sm_sub", parentSMDisplayName);

                string confirmMessage = LocalizationManager.Tr("dialog_animator_add_anim_msg") + "\n\n" +
                    LocalizationManager.TrFormat("dialog_animator_add_anim_detail", controllerPath, layerName, targetDesc, stateName, animationClipPath, speed);

                bool confirmed = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_add_anim_title"),
                    confirmMessage,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel"));

                if (!confirmed)
                    return Utility.Fail("User cancelled adding animation state.");

                var newState = parentSM.AddState(stateName);
                newState.motion = clip;
                newState.speed = speed;

                if (parentSM.defaultState == null)
                    parentSM.defaultState = newState;

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();

                string resultMsg = $"Successfully added animation state!\n" +
                    $" Controller: {controllerPath}\n" +
                    $" Layer: {layerName}\n" +
                    $" Target: {targetDesc}\n" +
                    $" State name: {stateName}\n" +
                    $" Animation clip: {animationClipPath}\n" +
                    $" Speed: {speed}";

                if (parentSM.defaultState == newState)
                    resultMsg += LocalizationManager.Tr("dialog_animator_add_anim_default_hint");

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Internal error adding animation state: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
