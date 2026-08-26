using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string AddAnimatorLayer(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString();
                float weight = argsJson["weight"] != null ? (float)argsJson["weight"] : 1f;
                string avatarMaskPath = argsJson["avatarMaskPath"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("Error: Missing required parameter 'controllerPath'.");
                if (string.IsNullOrEmpty(layerName))
                    return Utility.Fail("Error: Missing required parameter 'layerName'.");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"Error: Cannot find Animator Controller at -> {controllerPath}");

                var layers = controller.layers;
                foreach (var l in layers)
                {
                    if (l.name == layerName)
                        return Utility.Fail($"Error: A layer named '{layerName}' already exists in the Controller.");
                }

                AvatarMask avatarMask = null;
                if (!string.IsNullOrEmpty(avatarMaskPath))
                {
                    avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>(avatarMaskPath);
                    if (avatarMask == null)
                        return Utility.Fail($"Error: Cannot find Avatar Mask at -> {avatarMaskPath}");
                }

                string confirmMessage = LocalizationManager.Tr("dialog_animator_add_layer_msg") + "\n\n" +
                    LocalizationManager.TrFormat("dialog_animator_add_layer_detail", controllerPath, layerName, weight, avatarMask?.name ?? LocalizationManager.Tr("mask_none"));

                bool confirmed = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_add_layer_title"),
                    confirmMessage,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel"));

                if (!confirmed)
                    return Utility.Fail("User cancelled adding layer.");

                var newLayer = new AnimatorControllerLayer
                {
                    name = layerName,
                    stateMachine = new AnimatorStateMachine(),
                    defaultWeight = weight,
                    avatarMask = avatarMask,
                    blendingMode = AnimatorLayerBlendingMode.Override,
                    iKPass = false,
                    syncedLayerIndex = -1
                };
                newLayer.stateMachine.name = layerName;

                if (AssetDatabase.GetAssetPath(newLayer.stateMachine) != controllerPath)
                {
                    AssetDatabase.AddObjectToAsset(newLayer.stateMachine, controller);
                }

                controller.AddLayer(newLayer);

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();

                string resultMsg = $"Successfully added layer!\n" +
                    $" Controller: {controllerPath}\n" +
                    $" Layer name: {layerName}\n" +
                    $" Weight: {weight}\n" +
                    $" Mask: {avatarMask?.name ?? "None"}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Internal error adding layer: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
