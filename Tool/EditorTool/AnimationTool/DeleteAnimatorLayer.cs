using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string DeleteAnimatorLayer(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(layerName))
                    return Utility.Fail("错误：缺少必填参数。");
                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                if (layerName == "Base Layer")
                    return Utility.Fail("错误：不能删除 Base Layer。");

                var layers = controller.layers;
                int targetIndex = -1;
                for (int i = 0; i < layers.Length; i++) { if (layers[i].name == layerName) { targetIndex = i; break; } }
                if (targetIndex < 0) return Utility.Fail($"找不到图层 '{layerName}'");

                if (!Utility.ShowConfirmDialog("删除图层", $"确定删除图层 '{layerName}'？\nController: {controllerPath}\n（该操作不可撤销）", "确定删除", "取消"))
                    return Utility.Success("已取消。");

                var list = new System.Collections.Generic.List<AnimatorControllerLayer>(layers);
                var removedLayer = list[targetIndex];
                list.RemoveAt(targetIndex);
                controller.layers = list.ToArray();

                if (removedLayer.stateMachine != null)
                    Object.DestroyImmediate(removedLayer.stateMachine, true);

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已删除图层 '{layerName}'");
            }
            catch (System.Exception e) { return Utility.Fail($"删除图层时出错: {e.Message}"); }
        }

        private AnimatorControllerLayer FindLayer(AnimatorController controller, string name)
        {
            foreach (var l in controller.layers) if (l.name == name) return l;
            return null;
        }
    }
}
