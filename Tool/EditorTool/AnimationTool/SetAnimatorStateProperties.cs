using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetAnimatorStateProperties(string args)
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

                AnimatorState state = null;
                foreach (var s in sm.states) { if (s.state.name == stateName) { state = s.state; break; } }
                if (state == null) return Utility.Fail($"Cannot find state '{stateName}' in '{sm.name}'");

                string changes = "";

                if (argsJson["speed"] != null) { float v = (float)argsJson["speed"]; changes += $"\n  Speed: {state.speed} -> {v}"; state.speed = v; }
                if (argsJson["mirror"] != null) { bool v = (bool)argsJson["mirror"]; changes += $"\n  Mirror: {state.mirror} -> {v}"; state.mirror = v; }
                if (argsJson["tag"] != null) { string v = argsJson["tag"].ToString(); changes += $"\n  Tag: '{state.tag}' -> '{v}'"; state.tag = v; }

                if (argsJson["clearAnimation"] != null && (bool)argsJson["clearAnimation"])
                {
                    string oldInfo = state.motion != null ? state.motion.name : "None";
                    changes += $"\n  Animation: {oldInfo} -> None";
                    state.motion = null;
                }

                if (argsJson["animationClipPath"] != null)
                {
                    string path = argsJson["animationClipPath"].ToString();
                    string desiredName = argsJson["animationName"]?.ToString();

                    AnimationClip clip = null;
                    if (!string.IsNullOrEmpty(desiredName))
                    {
                        var allAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                        foreach (var asset in allAssets)
                        {
                            if (asset is AnimationClip ac && ac.name == desiredName)
                            {
                                clip = ac;
                                break;
                            }
                        }
                        if (clip == null) return Utility.Fail($"Cannot find animation clip named '{desiredName}' in '{path}'");
                    }
                    else
                    {
                        clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    }

                    if (clip == null) return Utility.Fail($"Cannot find animation clip -> {path}");
                    string oldInfo = state.motion != null ? state.motion.name : "None";
                    changes += $"\n  Animation: {oldInfo} -> {clip.name}";
                    state.motion = clip;
                }

                if (argsJson["loop"] != null)
                {
                    bool v = (bool)argsJson["loop"];
                    if (state.motion is AnimationClip clip)
                    {
                        var serialized = new SerializedObject(clip);
                        var loopProp = serialized.FindProperty("m_AnimationClipSettings.m_LoopTime");
                        if (loopProp != null)
                        {
                            changes += $"\n  Loop: {loopProp.boolValue} -> {v}";
                            loopProp.boolValue = v;
                            serialized.ApplyModifiedProperties();
                        }
                    }
                    else
                    {
                        changes += $"\n  Loop: (cannot set, current motion is not an AnimationClip)";
                    }
                }

                if (string.IsNullOrEmpty(changes)) return Utility.Fail("No properties specified to modify.");

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_set_state_props_title"),
                    LocalizationManager.TrFormat("dialog_animator_set_state_props_msg", stateName) + "\n" + changes,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled modifying the state properties.");

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Modified state '{stateName}':{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"Error modifying state properties: {e.Message}"); }
        }
    }
}
