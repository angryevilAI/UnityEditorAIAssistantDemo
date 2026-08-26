using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string DeleteAnimatorLayer(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(layerName))
                    return Utility.Fail("Error: Missing required parameters.");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                if (layerName == "Base Layer")
                    return Utility.Fail("Error: Cannot delete Base Layer.");

                var layers = controller.layers;
                int targetIndex = -1;
                for (int i = 0; i < layers.Length; i++) { if (layers[i].name == layerName) { targetIndex = i; break; } }
                if (targetIndex < 0) return Utility.Fail($"Cannot find layer '{layerName}'");

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_delete_layer_title"),
                    LocalizationManager.TrFormat("dialog_animator_delete_layer_msg", layerName, controllerPath),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled deleting the layer.");

                var list = new System.Collections.Generic.List<AnimatorControllerLayer>(layers);
                var removedLayer = list[targetIndex];
                list.RemoveAt(targetIndex);
                controller.layers = list.ToArray();

                if (removedLayer.stateMachine != null)
                    Object.DestroyImmediate(removedLayer.stateMachine, true);

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Deleted layer '{layerName}'");
            }
            catch (System.Exception e) { return Utility.Fail($"Error deleting layer: {e.Message}"); }
        }

        private AnimatorControllerLayer FindLayer(AnimatorController controller, string name)
        {
            foreach (var l in controller.layers) if (l.name == name) return l;
            return null;
        }
    }
}
