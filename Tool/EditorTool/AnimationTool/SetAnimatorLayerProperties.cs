using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetAnimatorLayerProperties(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString();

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
                int targetIndex = -1;
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i].name == layerName)
                    {
                        targetIndex = i;
                        break;
                    }
                }

                if (targetIndex < 0)
                    return Utility.Fail($"Error: Cannot find layer '{layerName}'. Available layers: {string.Join(", ", System.Array.ConvertAll(layers, l => l.name))}");

                var targetLayer = layers[targetIndex];

                string changesSummary = "";
                bool hasChanges = false;

                if (argsJson["weight"] != null)
                {
                    float weight = (float)argsJson["weight"];
                    changesSummary += $"\n  Weight: {targetLayer.defaultWeight} -> {weight}";
                    targetLayer.defaultWeight = weight;
                    hasChanges = true;
                }

                if (argsJson["blendingMode"] != null)
                {
                    string modeStr = argsJson["blendingMode"].ToString();
                    AnimatorLayerBlendingMode mode;
                    switch (modeStr)
                    {
                        case "Override": mode = AnimatorLayerBlendingMode.Override; break;
                        case "Additive": mode = AnimatorLayerBlendingMode.Additive; break;
                        default:
                            return Utility.Fail($"Error: Unknown blending mode '{modeStr}', valid values: Override, Additive");
                    }
                    changesSummary += $"\n  Blending mode: {targetLayer.blendingMode} -> {mode}";
                    targetLayer.blendingMode = mode;
                    hasChanges = true;
                }

                if (argsJson["avatarMaskPath"] != null)
                {
                    string maskPath = argsJson["avatarMaskPath"].ToString();
                    AvatarMask mask = null;
                    if (!string.IsNullOrEmpty(maskPath))
                    {
                        mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
                        if (mask == null)
                            return Utility.Fail($"Error: Cannot find Avatar Mask at -> {maskPath}");
                    }
                    string oldMaskName = targetLayer.avatarMask?.name ?? "None";
                    string newMaskName = mask?.name ?? "None";
                    changesSummary += $"\n  Mask: {oldMaskName} -> {newMaskName}";
                    targetLayer.avatarMask = mask;
                    hasChanges = true;
                }

                if (argsJson["syncedLayerIndex"] != null)
                {
                    int syncIndex = (int)argsJson["syncedLayerIndex"];
                    if (syncIndex < -1 || syncIndex >= layers.Length)
                        return Utility.Fail($"Error: Invalid synced layer index {syncIndex}. Valid range: -1 to {layers.Length - 1}");
                    if (syncIndex == targetIndex)
                        return Utility.Fail("Error: Cannot sync a layer to itself.");
                    string oldSync = targetLayer.syncedLayerIndex >= 0 ? $"Layer[{targetLayer.syncedLayerIndex}]" : "None";
                    string newSync = syncIndex >= 0 ? $"Layer[{syncIndex}]" : "None";
                    changesSummary += $"\n  Sync source: {oldSync} -> {newSync}";
                    targetLayer.syncedLayerIndex = syncIndex;
                    hasChanges = true;
                }

                if (argsJson["syncedLayerAffectsTiming"] != null)
                {
                    bool affectsTiming = (bool)argsJson["syncedLayerAffectsTiming"];
                    changesSummary += $"\n  Sync affects timing: {targetLayer.syncedLayerAffectsTiming} -> {affectsTiming}";
                    targetLayer.syncedLayerAffectsTiming = affectsTiming;
                    hasChanges = true;
                }

                if (argsJson["iKPass"] != null)
                {
                    bool iKPass = (bool)argsJson["iKPass"];
                    changesSummary += $"\n  IK Pass: {targetLayer.iKPass} -> {iKPass}";
                    targetLayer.iKPass = iKPass;
                    hasChanges = true;
                }

                if (!hasChanges)
                    return Utility.Fail("Error: No properties specified to modify. Please provide at least one property parameter.");

                string confirmMessage = LocalizationManager.TrFormat("dialog_animator_set_layer_props_msg", layerName) + "\n\n" +
                    LocalizationManager.TrFormat("dialog_animator_set_layer_props_detail", controllerPath, layerName, changesSummary);

                bool confirmed = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_set_layer_props_title"),
                    confirmMessage,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel"));

                if (!confirmed)
                    return Utility.Fail("User cancelled modifying layer properties.");

                layers[targetIndex] = targetLayer;
                controller.layers = layers;

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();

                string resultMsg = $"Successfully modified layer properties!\n" +
                    $" Controller: {controllerPath}\n" +
                    $" Layer: {layerName}\n" +
                    $" Changes: {changesSummary}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"Internal error modifying layer properties: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
