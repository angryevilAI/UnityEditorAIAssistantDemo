using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string DeleteSubStateMachine(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string name = argsJson["name"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(name))
                    return Utility.Fail("错误：缺少必填参数。");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"找不到层 '{layerName}'");

                var parentSM = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (parentSM == null) return Utility.Fail($"找不到父状态机");

                AnimatorStateMachine targetSM = null;
                foreach (var sub in parentSM.stateMachines) { if (sub.stateMachine.name == name) { targetSM = sub.stateMachine; break; } }
                if (targetSM == null) return Utility.Fail($"在 '{parentSM.name}' 中找不到子状态机 '{name}'");

                if (!Utility.ShowConfirmDialog("删除子状态机", $"确定删除子状态机 '{name}'？\nController: {controllerPath}\n层: {layerName}\n父状态机: {parentSM.name}", "确定删除", "取消"))
                    return Utility.Success("已取消。");

                parentSM.RemoveStateMachine(targetSM);
                Object.DestroyImmediate(targetSM, true);
                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已删除子状态机 '{name}'");
            }
            catch (System.Exception e) { return Utility.Fail($"删除子状态机时出错: {e.Message}"); }
        }
    }
}
