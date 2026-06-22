using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string DeleteAnimatorState(string args)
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
                if (sm == null) return Utility.Fail($"找不到状态机");

                AnimatorState targetState = null;
                foreach (var s in sm.states) { if (s.state.name == stateName) { targetState = s.state; break; } }
                if (targetState == null) return Utility.Fail($"在 '{sm.name}' 中找不到状态 '{stateName}'");

                if (!Utility.ShowConfirmDialog("删除状态", $"确定删除状态 '{stateName}'？\nController: {controllerPath}\n层: {layerName}\n状态机: {sm.name}", "确定删除", "取消"))
                    return Utility.Success("已取消。");

                sm.RemoveState(targetState);
                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已删除状态 '{stateName}'");
            }
            catch (System.Exception e) { return Utility.Fail($"删除状态时出错: {e.Message}"); }
        }
    }
}
