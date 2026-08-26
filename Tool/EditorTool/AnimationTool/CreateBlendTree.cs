using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string CreateBlendTree(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();
                string blendType = argsJson["blendType"]?.ToString();
                string blendParameter = argsJson["blendParameter"]?.ToString();
                string blendParameterY = argsJson["blendParameterY"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(stateName) || string.IsNullOrEmpty(blendType) || string.IsNullOrEmpty(blendParameter))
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

                BlendTreeType btType;
                switch (blendType)
                {
                    case "Simple1D": btType = BlendTreeType.Simple1D; break;
                    case "SimpleDirectional2D": btType = BlendTreeType.SimpleDirectional2D; break;
                    case "FreeformDirectional2D": btType = BlendTreeType.FreeformDirectional2D; break;
                    case "FreeformCartesian2D": btType = BlendTreeType.FreeformCartesian2D; break;
                    default: return Utility.Fail($"Unknown blend type '{blendType}'");
                }

                bool is2D = btType != BlendTreeType.Simple1D;

                var blendTree = new BlendTree();
                blendTree.name = "Blend Tree";
                blendTree.blendType = btType;
                blendTree.blendParameter = blendParameter;
                if (is2D) blendTree.blendParameterY = blendParameterY ?? blendParameter;
                blendTree.useAutomaticThresholds = true;

                int childCount = 0;
                if (argsJson["children"] != null && argsJson["children"].Type == JTokenType.Array)
                {
                    var children = (JArray)argsJson["children"];
                    childCount = children.Count;
                    blendTree.useAutomaticThresholds = false;

                    float minThreshold = float.MaxValue, maxThreshold = float.MinValue;
                    foreach (var child in children)
                    {
                        string motionPath = child["motion"]?.ToString();
                        float threshold = child["threshold"] != null ? (float)child["threshold"] : 0f;
                        float thresholdY = child["thresholdY"] != null ? (float)child["thresholdY"] : 0f;

                        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(motionPath);
                        if (clip == null) return Utility.Fail($"Cannot find animation clip -> {motionPath}");

                        if (is2D)
                            blendTree.AddChild(clip, new Vector2(threshold, thresholdY));
                        else
                            blendTree.AddChild(clip, threshold);

                        if (threshold < minThreshold) minThreshold = threshold;
                        if (threshold > maxThreshold) maxThreshold = threshold;
                    }

                    blendTree.minThreshold = minThreshold;
                    blendTree.maxThreshold = maxThreshold;
                }

                AssetDatabase.AddObjectToAsset(blendTree, controller);

                string oldMotion = state.motion != null ? state.motion.name : "None";
                state.motion = blendTree;

                string changes = $"\n  Previous motion: {oldMotion} -> Blend Tree ({blendType})\n  Parameter: {blendParameter}";
                if (is2D) changes += $" / {blendTree.blendParameterY}";
                if (childCount > 0) changes += $"\n  Children: {childCount}";

                if (!Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_animator_create_blendtree_title"),
                    LocalizationManager.TrFormat("dialog_animator_create_blendtree_msg", stateName) + "\n" + changes,
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")))
                {
                    Object.DestroyImmediate(blendTree, true);
                    return Utility.Fail("User cancelled creating the Blend Tree.");
                }

                EditorUtility.SetDirty(controller);
                _toolEnvironment.NotifyAssetModified();
                return Utility.Success($"Created Blend Tree on state '{stateName}':{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"Error creating Blend Tree: {e.Message}"); }
        }
    }
}
