using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetAnimatorStatePosition(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(stateName))
                    return Utility.Fail("Missing required parameters");
                if (argsJson["positionX"] == null || argsJson["positionY"] == null)
                    return Utility.Fail("Missing positionX or positionY");

                float posX = (float)argsJson["positionX"];
                float posY = (float)argsJson["positionY"];

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"Cannot find Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"Cannot find layer '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("Cannot find state machine");

                bool found = false;
                var states = sm.states;
                for (int i = 0; i < states.Length; i++)
                {
                    if (states[i].state.name == stateName)
                    {
                        if (!Utility.ShowConfirmDialog(_toolEnvironment,
                            LocalizationManager.Tr("dialog_animator_set_state_pos_title"),
                            LocalizationManager.TrFormat("dialog_animator_set_state_pos_msg", stateName, posX, posY),
                            LocalizationManager.Tr("btn_ok"),
                            LocalizationManager.Tr("btn_cancel")))
                            return Utility.Fail("User cancelled setting the state position.");
                        states[i].position = new Vector3(posX, posY, 0);
                        found = true;
                        break;
                    }
                }

                if (!found) return Utility.Fail($"Cannot find state '{stateName}' in '{sm.name}'");

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Set state '{stateName}' position to ({posX}, {posY})");
            }
            catch (System.Exception e) { return Utility.Fail($"Error setting state position: {e.Message}"); }
        }
    }
}
