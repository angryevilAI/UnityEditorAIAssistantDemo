using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetAnimatorStatePosition(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string controllerPath = argsJson["controllerPath"]?.ToString();
                string stateName = argsJson["stateName"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString() ?? "Base Layer";
                string parentStateMachineName = argsJson["parentStateMachineName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath) || string.IsNullOrEmpty(stateName))
                    return Utility.Fail("缺少必填参数");
                if (argsJson["positionX"] == null || argsJson["positionY"] == null)
                    return Utility.Fail("缺少 positionX 或 positionY");

                float posX = (float)argsJson["positionX"];
                float posY = (float)argsJson["positionY"];

                if (!controllerPath.EndsWith(".controller")) controllerPath += ".controller";
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null) return Utility.Fail($"找不到 Controller -> {controllerPath}");

                var layer = FindLayer(controller, layerName);
                if (layer == null) return Utility.Fail($"找不到层 '{layerName}'");

                var sm = string.IsNullOrEmpty(parentStateMachineName) ? layer.stateMachine : FindSubStateMachine(layer.stateMachine, parentStateMachineName);
                if (sm == null) return Utility.Fail("找不到状态机");

                bool found = false;
                var states = sm.states;
                for (int i = 0; i < states.Length; i++)
                {
                    if (states[i].state.name == stateName)
                    {
                        if (!Utility.ShowConfirmDialog("设置状态位置", $"确定将状态 '{stateName}' 位置设为 ({posX}, {posY})？", "确定", "取消"))
                            return Utility.Success("已取消。");
                        states[i].position = new Vector3(posX, posY, 0);
                        found = true;
                        break;
                    }
                }

                if (!found) return Utility.Fail($"在 '{sm.name}' 中找不到状态 '{stateName}'");

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();
                return Utility.Success($"已设置状态 '{stateName}' 位置为 ({posX}, {posY})");
            }
            catch (System.Exception e) { return Utility.Fail($"设置状态位置时出错: {e.Message}"); }
        }
    }
}
