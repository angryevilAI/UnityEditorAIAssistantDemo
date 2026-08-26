using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetBlendTreeProperties(string args)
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

                if (!(state.motion is BlendTree blendTree))
                    return Utility.Fail($"State '{stateName}' does not have a Blend Tree motion.");

                string changes = "";

                if (argsJson["blendType"] != null)
                {
                    string typeStr = argsJson["blendType"].ToString();
                    BlendTreeType newType;
                    switch (typeStr)
                    {
                        case "Simple1D": newType = BlendTreeType.Simple1D; break;
                        case "SimpleDirectional2D": newType = BlendTreeType.SimpleDirectional2D; break;
                        case "FreeformDirectional2D": newType = BlendTreeType.FreeformDirectional2D; break;
                        case "FreeformCartesian2D": newType = BlendTreeType.FreeformCartesian2D; break;
                        default: return Utility.Fail($"Unknown blend type '{typeStr}'");
                    }
                    changes += $"\n  Blend type: {blendTree.blendType} -> {newType}";
                    blendTree.blendType = newType;
                }

                bool is2D = blendTree.blendType != BlendTreeType.Simple1D;

                if (argsJson["blendParameter"] != null)
                {
                    string v = argsJson["blendParameter"].ToString();
                    if (!string.IsNullOrEmpty(v))
                    {
                        changes += $"\n  Parameter: {blendTree.blendParameter} -> {v}";
                        blendTree.blendParameter = v;
                    }
                }
                if (argsJson["blendParameterY"] != null)
                {
                    string v = argsJson["blendParameterY"].ToString();
                    changes += $"\n  ParameterY: {blendTree.blendParameterY} -> {v}";
                    blendTree.blendParameterY = v;
                }

                if (argsJson["useAutomaticThresholds"] != null)
                {
                    bool v = (bool)argsJson["useAutomaticThresholds"];
                    changes += $"\n  Auto thresholds: {blendTree.useAutomaticThresholds} -> {v}";
                    blendTree.useAutomaticThresholds = v;
                }

                int originalChildCount = blendTree.children.Length;

                if (argsJson["children"] != null && argsJson["children"].Type == JTokenType.Array)
                {
                    var children = (JArray)argsJson["children"];
                    while (blendTree.children.Length > 0) blendTree.RemoveChild(0);
                    blendTree.useAutomaticThresholds = false;
                    float minT = float.MaxValue, maxT = float.MinValue;
                    foreach (var child in children)
                    {
                        string motionPath = child["motion"]?.ToString();
                        string animName = child["animationName"]?.ToString();
                        float threshold = child["threshold"] != null ? (float)child["threshold"] : 0f;
                        float thresholdY = child["thresholdY"] != null ? (float)child["thresholdY"] : 0f;

                        AnimationClip clip = null;
                        if (!string.IsNullOrEmpty(animName))
                        {
                            var all = AssetDatabase.LoadAllAssetsAtPath(motionPath);
                            foreach (var a in all) { if (a is AnimationClip ac && ac.name == animName) { clip = ac; break; } }
                        }
                        else
                        {
                            clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(motionPath);
                        }
                        if (clip == null) return Utility.Fail($"Cannot find animation clip -> {motionPath}");

                        if (is2D) blendTree.AddChild(clip, new Vector2(threshold, thresholdY));
                        else blendTree.AddChild(clip, threshold);
                        if (threshold < minT) minT = threshold;
                        if (threshold > maxT) maxT = threshold;
                    }
                    blendTree.minThreshold = minT; blendTree.maxThreshold = maxT;
                    changes += $"\n  Children: {originalChildCount} -> {children.Count} (replaced)";
                }

                if (argsJson["addChildren"] != null && argsJson["addChildren"].Type == JTokenType.Array)
                {
                    var addChildren = (JArray)argsJson["addChildren"];
                    int added = 0;
                    foreach (var child in addChildren)
                    {
                        string motionPath = child["motion"]?.ToString();
                        string animName = child["animationName"]?.ToString();
                        float threshold = child["threshold"] != null ? (float)child["threshold"] : 0f;
                        float thresholdY = child["thresholdY"] != null ? (float)child["thresholdY"] : 0f;

                        AnimationClip clip = null;
                        if (!string.IsNullOrEmpty(animName))
                        {
                            var all = AssetDatabase.LoadAllAssetsAtPath(motionPath);
                            foreach (var a in all) { if (a is AnimationClip ac && ac.name == animName) { clip = ac; break; } }
                        }
                        else
                        {
                            clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(motionPath);
                        }
                        if (clip == null) return Utility.Fail($"Cannot find animation clip -> {motionPath}");

                        if (is2D) blendTree.AddChild(clip, new Vector2(threshold, thresholdY));
                        else blendTree.AddChild(clip, threshold);
                        added++;
                    }
                    changes += $"\n  Added children: {added}";
                }

                if (string.IsNullOrEmpty(changes))
                    return Utility.Fail("No properties specified to modify.");

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_set_blendtree_title"),
                    LocalizationManager.TrFormat("dialog_animator_set_blendtree_msg", stateName) + "\n" + changes,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                    return Utility.Fail("User cancelled modifying the Blend Tree.");

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Modified Blend Tree:{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"Error modifying Blend Tree: {e.Message}"); }
        }
    }
}
