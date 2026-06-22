using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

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

                string changes = "";

                if (argsJson["speed"] != null) { float v = (float)argsJson["speed"]; changes += $"\n  速度: {state.speed} -> {v}"; state.speed = v; }
                if (argsJson["mirror"] != null) { bool v = (bool)argsJson["mirror"]; changes += $"\n  镜像: {state.mirror} -> {v}"; state.mirror = v; }
                if (argsJson["tag"] != null) { string v = argsJson["tag"].ToString(); changes += $"\n  标签: '{state.tag}' -> '{v}'"; state.tag = v; }

                // 清空动画
                if (argsJson["clearAnimation"] != null && (bool)argsJson["clearAnimation"])
                {
                    string oldInfo = state.motion != null ? state.motion.name : "无";
                    changes += $"\n  动画: {oldInfo} -> 无";
                    state.motion = null;
                }

                // 替换动画（支持 FBX 多动画名称筛选）
                if (argsJson["animationClipPath"] != null)
                {
                    string path = argsJson["animationClipPath"].ToString();
                    string desiredName = argsJson["animationName"]?.ToString();

                    AnimationClip clip = null;
                    if (!string.IsNullOrEmpty(desiredName))
                    {
                        // 按名称从 FBX 中查找指定动画
                        var allAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                        foreach (var asset in allAssets)
                        {
                            if (asset is AnimationClip ac && ac.name == desiredName)
                            {
                                clip = ac;
                                break;
                            }
                        }
                        if (clip == null) return Utility.Fail($"在 '{path}' 中找不到名为 '{desiredName}' 的动画剪辑");
                    }
                    else
                    {
                        clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    }

                    if (clip == null) return Utility.Fail($"找不到动画剪辑 -> {path}");
                    string oldInfo = state.motion != null ? state.motion.name : "无";
                    changes += $"\n  动画: {oldInfo} -> {clip.name}";
                    state.motion = clip;
                }

                // 设置循环
                if (argsJson["loop"] != null)
                {
                    bool v = (bool)argsJson["loop"];
                    // 通过 SerializedObject 设置循环
                    if (state.motion is AnimationClip clip)
                    {
                        var serialized = new SerializedObject(clip);
                        var loopProp = serialized.FindProperty("m_AnimationClipSettings.m_LoopTime");
                        if (loopProp != null)
                        {
                            changes += $"\n  循环: {loopProp.boolValue} -> {v}";
                            loopProp.boolValue = v;
                            serialized.ApplyModifiedProperties();
                        }
                    }
                    else
                    {
                        // 对 BlendTree 或 null motion 无法设置循环
                        changes += $"\n  循环: (无法设置，当前 motion 不是 AnimationClip)";
                    }
                }

                if (string.IsNullOrEmpty(changes)) return Utility.Fail("未指定要修改的属性。");

                if (!Utility.ShowConfirmDialog("修改状态属性", $"确定修改状态 '{stateName}'？\n{changes}", "确定", "取消"))
                    return Utility.Success("已取消。");

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已修改状态 '{stateName}':{changes}");
            }
            catch (System.Exception e) { return Utility.Fail($"修改状态属性时出错: {e.Message}"); }
        }
    }
}
