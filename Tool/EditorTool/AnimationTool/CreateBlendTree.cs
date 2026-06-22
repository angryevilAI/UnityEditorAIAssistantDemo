using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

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
                    return Utility.Fail("错误：缺少必填参数。");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"找不到层 '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("找不到状态机");

                AnimatorState state = null;
                foreach (var s in sm.states) { if (s.state.name == stateName) { state = s.state; break; } }
                if (state == null) return Utility.Fail($"在 '{sm.name}' 中找不到状态 '{stateName}'");

                BlendTreeType btType;
                switch (blendType)
                {
                    case "Simple1D": btType = BlendTreeType.Simple1D; break;
                    case "SimpleDirectional2D": btType = BlendTreeType.SimpleDirectional2D; break;
                    case "FreeformDirectional2D": btType = BlendTreeType.FreeformDirectional2D; break;
                    case "FreeformCartesian2D": btType = BlendTreeType.FreeformCartesian2D; break;
                    default: return Utility.Fail($"未知混合类型 '{blendType}'");
                }

                bool is2D = btType != BlendTreeType.Simple1D;

                // 创建 Blend Tree
                var blendTree = new BlendTree();
                blendTree.name = "Blend Tree";
                blendTree.blendType = btType;
                blendTree.blendParameter = blendParameter;
                if (is2D) blendTree.blendParameterY = blendParameterY ?? blendParameter;
                blendTree.useAutomaticThresholds = true;

                // 添加子动画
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
                        if (clip == null) return Utility.Fail($"找不到动画剪辑 -> {motionPath}");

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

                // 将 Blend Tree 添加到 Controller 资产中
                AssetDatabase.AddObjectToAsset(blendTree, controller);

                // 替换状态的 motion
                string oldMotion = state.motion != null ? state.motion.name : "无";
                state.motion = blendTree;

                string changes = $"\n  原动画: {oldMotion} -> Blend Tree ({blendType})\n  参数: {blendParameter}";
                if (is2D) changes += $" / {blendTree.blendParameterY}";
                if (childCount > 0) changes += $"\n  子动画: {childCount} 个";

                if (!Utility.ShowConfirmDialog("创建 Blend Tree", $"确定在状态 '{stateName}' 上创建 Blend Tree？\n{changes}", "确定", "取消"))
                {
                    Object.DestroyImmediate(blendTree, true);
                    return Utility.Success("已取消。");
                }

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已在状态 '{stateName}' 上创建 Blend Tree:{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"创建 Blend Tree 时出错: {e.Message}"); }
        }
    }
}
