using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AnimationTool
    {
        public string SetAnimatorLayerProperties(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);

                string controllerPath = argsJson["controllerPath"]?.ToString();
                string layerName = argsJson["layerName"]?.ToString();

                if (string.IsNullOrEmpty(controllerPath))
                    return Utility.Fail("错误：缺少必填参数 controllerPath。");
                if (string.IsNullOrEmpty(layerName))
                    return Utility.Fail("错误：缺少必填参数 layerName。");

                if (!controllerPath.EndsWith(".controller"))
                    controllerPath += ".controller";

                // 加载 Controller
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                if (controller == null)
                    return Utility.Fail($"错误：找不到指定路径的 Animator Controller -> {controllerPath}");

                // 查找目标图层
                var layers = controller.layers;
                int targetIndex = -1;
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i].name == layerName)
                    {
                        targetIndex = i;
                        break;
                    }
                }

                if (targetIndex < 0)
                    return Utility.Fail($"错误：找不到名为 '{layerName}' 的图层。可用层: {string.Join(", ", System.Array.ConvertAll(layers, l => l.name))}");

                var targetLayer = layers[targetIndex];

                // 收集修改内容
                string changesSummary = "";
                bool hasChanges = false;

                // 权重
                if (argsJson["weight"] != null)
                {
                    float weight = (float)argsJson["weight"];
                    changesSummary += $"\n  权重: {targetLayer.defaultWeight} -> {weight}";
                    targetLayer.defaultWeight = weight;
                    hasChanges = true;
                }

                // 混合模式
                if (argsJson["blendingMode"] != null)
                {
                    string modeStr = argsJson["blendingMode"].ToString();
                    AnimatorLayerBlendingMode mode;
                    switch (modeStr)
                    {
                        case "Override": mode = AnimatorLayerBlendingMode.Override; break;
                        case "Additive": mode = AnimatorLayerBlendingMode.Additive; break;
                        default:
                            return Utility.Fail($"错误：未知的混合模式 '{modeStr}'，可选值: Override, Additive");
                    }
                    changesSummary += $"\n  混合模式: {targetLayer.blendingMode} -> {mode}";
                    targetLayer.blendingMode = mode;
                    hasChanges = true;
                }

                // 遮罩
                if (argsJson["avatarMaskPath"] != null)
                {
                    string maskPath = argsJson["avatarMaskPath"].ToString();
                    AvatarMask mask = null;
                    if (!string.IsNullOrEmpty(maskPath))
                    {
                        mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
                        if (mask == null)
                            return Utility.Fail($"错误：找不到指定路径的 Avatar Mask -> {maskPath}");
                    }
                    string oldMaskName = targetLayer.avatarMask?.name ?? "无";
                    string newMaskName = mask?.name ?? "无";
                    changesSummary += $"\n  遮罩: {oldMaskName} -> {newMaskName}";
                    targetLayer.avatarMask = mask;
                    hasChanges = true;
                }

                // 同步源图层
                if (argsJson["syncedLayerIndex"] != null)
                {
                    int syncIndex = (int)argsJson["syncedLayerIndex"];
                    if (syncIndex < -1 || syncIndex >= layers.Length)
                        return Utility.Fail($"错误：无效的同步图层索引 {syncIndex}，有效范围: -1 到 {layers.Length - 1}");
                    if (syncIndex == targetIndex)
                        return Utility.Fail("错误：不能将图层同步到自身。");
                    string oldSync = targetLayer.syncedLayerIndex >= 0 ? $"层[{targetLayer.syncedLayerIndex}]" : "无";
                    string newSync = syncIndex >= 0 ? $"层[{syncIndex}]" : "无";
                    changesSummary += $"\n  同步源: {oldSync} -> {newSync}";
                    targetLayer.syncedLayerIndex = syncIndex;
                    hasChanges = true;
                }

                // 同步图层是否影响定时
                if (argsJson["syncedLayerAffectsTiming"] != null)
                {
                    bool affectsTiming = (bool)argsJson["syncedLayerAffectsTiming"];
                    changesSummary += $"\n  同步影响定时: {targetLayer.syncedLayerAffectsTiming} -> {affectsTiming}";
                    targetLayer.syncedLayerAffectsTiming = affectsTiming;
                    hasChanges = true;
                }

                // IK Pass
                if (argsJson["iKPass"] != null)
                {
                    bool iKPass = (bool)argsJson["iKPass"];
                    changesSummary += $"\n  IK 通过: {targetLayer.iKPass} -> {iKPass}";
                    targetLayer.iKPass = iKPass;
                    hasChanges = true;
                }

                if (!hasChanges)
                    return Utility.Fail("错误：未指定任何要修改的属性。请至少提供一个属性参数。");

                // 弹出确认对话框
                string confirmMessage = $"确定要修改图层 '{layerName}' 的属性吗？\n\n" +
                    $"Controller：{controllerPath}\n" +
                    $"图层：{layerName}\n" +
                    $"修改内容：{changesSummary}";

                bool confirmed = Utility.ShowConfirmDialog(
                    "修改图层属性",
                    confirmMessage,
                    "确定修改",
                    "取消");

                if (!confirmed)
                    return Utility.Success("用户已取消修改图层属性。");

                // 应用修改
                layers[targetIndex] = targetLayer;
                controller.layers = layers;

                EditorUtility.SetDirty(controller);
                AssetTool.AssetModificationTracker.MarkAssetModified();

                string resultMsg = $"✅ 成功修改图层属性！\n" +
                    $"• Controller：{controllerPath}\n" +
                    $"• 图层：{layerName}\n" +
                    $"• 修改内容：{changesSummary}";

                return Utility.Success(resultMsg);
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"修改图层属性时发生内部错误: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
