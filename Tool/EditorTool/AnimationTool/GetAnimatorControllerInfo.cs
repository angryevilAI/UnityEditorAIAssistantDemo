using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string GetAnimatorControllerInfo(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("错误：缺少必填参数 controllerPath。");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"错误：找不到指定路径的 Animator Controller -> {controllerPath}");

                var root = new JObject
                {
                    ["name"] = controller.name,
                    ["path"] = controllerPath
                };

                // 参数
                var paramsArray = new JArray();
                foreach (var p in controller.parameters)
                {
                    var pObj = new JObject { ["name"] = p.name, ["type"] = p.type.ToString() };
                    switch (p.type)
                    {
                        case AnimatorControllerParameterType.Float: pObj["defaultValue"] = p.defaultFloat; break;
                        case AnimatorControllerParameterType.Int: pObj["defaultValue"] = p.defaultInt; break;
                        case AnimatorControllerParameterType.Bool:
                        case AnimatorControllerParameterType.Trigger: pObj["defaultValue"] = p.defaultBool; break;
                    }
                    paramsArray.Add(pObj);
                }
                root["parameters"] = paramsArray;

                // 层
                var layersArray = new JArray();
                foreach (var layer in controller.layers)
                {
                    var layerObj = new JObject
                    {
                        ["name"] = layer.name,
                        ["weight"] = layer.defaultWeight,
                        ["blendingMode"] = layer.blendingMode.ToString(),
                        ["syncedLayerIndex"] = layer.syncedLayerIndex,
                        ["avatarMask"] = layer.avatarMask?.name ?? "",
                        ["iKPass"] = layer.iKPass,
                        ["syncedLayerAffectsTiming"] = layer.syncedLayerAffectsTiming
                    };
                    layerObj["stateMachine"] = BuildStateMachineJson(layer.stateMachine);
                    layersArray.Add(layerObj);
                }
                root["layers"] = layersArray;

                return Utility.Success(root.ToString(Formatting.Indented));
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"获取 Animator Controller 信息时发生内部错误: {e.Message}\n{e.StackTrace}");
            }
        }

        private JObject BuildStateMachineJson(AnimatorStateMachine sm)
        {
            var obj = new JObject
            {
                ["name"] = sm.name,
                ["defaultState"] = sm.defaultState?.name ?? ""
            };

            // 状态
            var statesArray = new JArray();
            foreach (var child in sm.states)
            {
                var state = child.state;
                var sObj = new JObject
                {
                    ["name"] = state.name,
                    ["speed"] = state.speed,
                    ["loop"] = state.motion?.isLooping ?? false,
                    ["mirror"] = state.mirror,
                    ["tag"] = state.tag ?? ""
                };

                // Motion
                if (state.motion == null)
                    sObj["motion"] = null;
                else if (state.motion is BlendTree bt)
                    sObj["motion"] = BuildBlendTreeJson(bt);
                else
                {
                    sObj["motion"] = new JObject
                    {
                        ["type"] = "clip",
                        ["name"] = state.motion.name,
                        ["path"] = AssetDatabase.GetAssetPath(state.motion)
                    };
                }

                // 过渡
                var transArray = new JArray();
                foreach (var t in state.transitions)
                    transArray.Add(BuildTransitionJson(t));
                sObj["transitions"] = transArray;

                statesArray.Add(sObj);
            }
            obj["states"] = statesArray;

            // 子状态机
            var subArray = new JArray();
            foreach (var sub in sm.stateMachines)
                subArray.Add(BuildStateMachineJson(sub.stateMachine));
            obj["stateMachines"] = subArray;

            // Any State 过渡
            var anyArray = new JArray();
            foreach (var t in sm.anyStateTransitions)
                anyArray.Add(BuildTransitionJson(t));
            obj["anyStateTransitions"] = anyArray;

            // Entry 过渡
            var entryArray = new JArray();
            foreach (var t in sm.entryTransitions)
            {
                var entryObj = new JObject();
                string dest = t.destinationState?.name ?? "";
                string destSM = t.destinationStateMachine?.name ?? "";
                entryObj["destinationState"] = dest;
                entryObj["destinationStateMachine"] = destSM;
                var condArray = new JArray();
                foreach (var c in t.conditions)
                    condArray.Add(BuildConditionJson(c));
                entryObj["conditions"] = condArray;
                entryArray.Add(entryObj);
            }
            obj["entryTransitions"] = entryArray;

            return obj;
        }

        private JObject BuildBlendTreeJson(BlendTree bt)
        {
            var obj = new JObject
            {
                ["type"] = "blendTree",
                ["blendType"] = bt.blendType.ToString(),
                ["blendParameter"] = bt.blendParameter,
                ["blendParameterY"] = bt.blendParameterY ?? "",
                ["useAutomaticThresholds"] = bt.useAutomaticThresholds,
                ["minThreshold"] = bt.minThreshold,
                ["maxThreshold"] = bt.maxThreshold
            };
            var children = new JArray();
            bool is2D = bt.blendType != BlendTreeType.Simple1D;
            foreach (var c in bt.children)
            {
                var cObj = new JObject
                {
                    ["motion"] = c.motion?.name ?? "",
                    ["path"] = c.motion != null ? AssetDatabase.GetAssetPath(c.motion) : ""
                };
                if (is2D)
                {
                    cObj["thresholdX"] = c.position.x;
                    cObj["thresholdY"] = c.position.y;
                }
                else
                    cObj["threshold"] = c.threshold;
                children.Add(cObj);
            }
            obj["children"] = children;
            return obj;
        }

        private JObject BuildTransitionJson(AnimatorStateTransition t)
        {
            var obj = new JObject();
            if (t.destinationStateMachine != null)
                obj["destination"] = $"子状态机({t.destinationStateMachine.name})";
            else if (t.destinationState != null)
                obj["destination"] = t.destinationState.name;
            else
                obj["destination"] = "(Exit)";
            obj["hasExitTime"] = t.hasExitTime;
            obj["exitTime"] = t.exitTime;
            obj["duration"] = t.duration;
            obj["hasFixedDuration"] = t.hasFixedDuration;
            var condArray = new JArray();
            foreach (var c in t.conditions)
                condArray.Add(BuildConditionJson(c));
            obj["conditions"] = condArray;
            return obj;
        }

        private JObject BuildConditionJson(AnimatorCondition c)
        {
            return new JObject
            {
                ["mode"] = c.mode.ToString(),
                ["parameter"] = c.parameter,
                ["threshold"] = c.threshold
            };
        }
    }
}
