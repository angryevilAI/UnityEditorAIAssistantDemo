using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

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

                if (!(state.motion is BlendTree blendTree))
                    return Utility.Fail($"状态 '{stateName}' 的 Motion 不是 Blend Tree");

                string changes = "";

                // 修改混合类型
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
                        default: return Utility.Fail($"未知混合类型 '{typeStr}'");
                    }
                    changes += $"\n  混合类型: {blendTree.blendType} -> {newType}";
                    blendTree.blendType = newType;
                }

                bool is2D = blendTree.blendType != BlendTreeType.Simple1D;

                // 修改混合参数
                if (argsJson["blendParameter"] != null)
                {
                    string v = argsJson["blendParameter"].ToString();
                    if (!string.IsNullOrEmpty(v))
                    {
                        changes += $"\n  参数: {blendTree.blendParameter} -> {v}";
                        blendTree.blendParameter = v;
                    }
                }
                if (argsJson["blendParameterY"] != null)
                {
                    string v = argsJson["blendParameterY"].ToString();
                    changes += $"\n  参数Y: {blendTree.blendParameterY} -> {v}";
                    blendTree.blendParameterY = v;
                }

                // 自动阈值
                if (argsJson["useAutomaticThresholds"] != null)
                {
                    bool v = (bool)argsJson["useAutomaticThresholds"];
                    changes += $"\n  自动阈值: {blendTree.useAutomaticThresholds} -> {v}";
                    blendTree.useAutomaticThresholds = v;
                }

                int originalChildCount = blendTree.children.Length;

                // 替换所有子动画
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
                        if (clip == null) return Utility.Fail($"找不到动画剪辑 -> {motionPath}");

                        if (is2D) blendTree.AddChild(clip, new Vector2(threshold, thresholdY));
                        else blendTree.AddChild(clip, threshold);
                        if (threshold < minT) minT = threshold;
                        if (threshold > maxT) maxT = threshold;
                    }
                    blendTree.minThreshold = minT; blendTree.maxThreshold = maxT;
                    changes += $"\n  子动画: {originalChildCount} 个 -> {children.Count} 个（替换）";
                }

                // 追加子动画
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
                        if (clip == null) return Utility.Fail($"找不到动画剪辑 -> {motionPath}");

                        if (is2D) blendTree.AddChild(clip, new Vector2(threshold, thresholdY));
                        else blendTree.AddChild(clip, threshold);
                        added++;
                    }
                    changes += $"\n  追加子动画: {added} 个";
                }

                if (string.IsNullOrEmpty(changes))
                    return Utility.Fail("未指定要修改的属性。");

                if (!Utility.ShowConfirmDialog("修改 Blend Tree", $"确定修改状态 '{stateName}' 的 Blend Tree？\n{changes}", "确定", "取消"))
                    return Utility.Success("已取消。");

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已修改 Blend Tree:{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"修改 Blend Tree 时出错: {e.Message}"); }
        }
    }
}
