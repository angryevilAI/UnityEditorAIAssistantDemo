using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public class LightingTool : IToolProvider
    {
        public void RegisterTools(ToolRegister toolRegister)
        {
            toolRegister.AddSyncTool("GetLightingStatus", "获取当前光照烘焙的状态（是否正在烘焙、进度等）", null, GetLightingStatus);
            toolRegister.AddSyncTool("BakeLighting", "开始异步烘焙场景光照", null, BakeLighting);
            toolRegister.AddSyncTool("CancelLightingBake", "取消正在进行的烘焙", null, CancelLightingBake);
            toolRegister.AddSyncTool("ClearLightingData", "清除当前场景的所有光照贴图数据", null, ClearLightingData);
            toolRegister.AddSyncTool("OpenLightingWindow", "打开 Lighting 窗口", null, OpenLightingWindow);
            toolRegister.AddSyncTool("SetLightingSetting", "修改 Lighting 窗口中的光照设置参数。可修改的参数包括：lightmapResolution(光照贴图分辨率), maxAtlasSize(最大图集大小), directSampleCount/indirectSampleCount/environmentSampleCount(采样数), lightmapper(烘焙器: ProgressiveCPU/ProgressiveGPU), bounceCount(弹射次数), filterMode(None/Selective/Auto), mixedBakeMode(混合光照模式: IndirectOnly/Shadowmask/Subtractive)", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
                {
                    {"property", new ToolProperty(ToolType.String, "要修改的属性名，例如 lightmapResolution, maxAtlasSize, lightmapper")},
                    {"value", new ToolProperty(ToolType.String, "要设置的值。布尔值传 'true'/'false'；数字传数字字符串如 '2.0'；枚举传枚举名如 'ProgressiveGPU'、'Shadowmask'")}
                },
                required = new string[] { "property", "value" }
            }, SetLightingSetting);
        }

        public string GetLightingStatus(string args)
        {
            try
            {
                bool isRunning = Lightmapping.isRunning;
                float progress = Lightmapping.buildProgress;

                var status = new
                {
                    is_baking = isRunning,
                    progress = isRunning ? Math.Round(progress * 100, 1) + "%" : "无"
                };

                return Utility.Success(Newtonsoft.Json.JsonConvert.SerializeObject(status));
            }
            catch (Exception e)
            {
                return Utility.Fail($"获取光照状态失败: {e.Message}");
            }
        }

        public string BakeLighting(string args)
        {
            try
            {
                if (Lightmapping.isRunning)
                {
                    return Utility.Fail("光照烘焙正在进行中，请勿重复启动。");
                }

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    "确定要开始异步烘焙场景光照吗？",
                    "确定",
                    "取消"
                );

                if (!confirm)
                {
                    return Utility.Fail("用户取消了烘焙操作。");
                }

                Lightmapping.BakeAsync();
                return Utility.Success("已开始异步烘焙光照。");
            }
            catch (Exception e)
            {
                return Utility.Fail($"启动烘焙失败: {e.Message}");
            }
        }

        public string CancelLightingBake(string args)
        {
            try
            {
                if (!Lightmapping.isRunning)
                {
                    return Utility.Fail("当前没有正在进行的烘焙。");
                }

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    "确定要取消正在进行的烘焙吗？",
                    "确定",
                    "取消"
                );

                if (!confirm)
                {
                    return Utility.Fail("用户取消了操作。");
                }

                Lightmapping.Cancel();
                return Utility.Success("已取消光照烘焙。");
            }
            catch (Exception e)
            {
                return Utility.Fail($"取消烘焙失败: {e.Message}");
            }
        }

        public string ClearLightingData(string args)
        {
            try
            {
                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    "确定要清除当前场景的所有光照贴图数据吗？\n此操作不可撤销。",
                    "确定清除",
                    "取消"
                );

                if (!confirm)
                {
                    return Utility.Fail("用户取消了清除操作。");
                }

                Lightmapping.Clear();
                return Utility.Success("已清除当前场景的光照贴图数据。");
            }
            catch (Exception e)
            {
                return Utility.Fail($"清除光照数据失败: {e.Message}");
            }
        }

        public string OpenLightingWindow(string args)
        {
            try
            {
                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    "确定要打开 Lighting 窗口吗？",
                    "确定",
                    "取消"
                );

                if (!confirm)
                {
                    return Utility.Fail("用户取消了操作。");
                }

                EditorApplication.ExecuteMenuItem("Window/Rendering/Lighting");
                return Utility.Success("已打开 Lighting 窗口。");
            }
            catch (Exception e)
            {
                return Utility.Fail($"打开 Lighting 窗口失败: {e.Message}");
            }
        }

        public string SetLightingSetting(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string propertyName = argsJson["property"]?.ToString();
                string valueStr = argsJson["value"]?.ToString();

                if (string.IsNullOrEmpty(propertyName) || string.IsNullOrEmpty(valueStr))
                {
                    return Utility.Fail("参数错误：必须提供 property 和 value");
                }

                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    $"确定要将 LightingSettings.{propertyName} 设置为 {valueStr} 吗？",
                    "确定",
                    "取消"
                );

                if (!confirm)
                {
                    return Utility.Fail("用户取消了操作。");
                }

                var settings = Lightmapping.lightingSettings;
                if (settings == null)
                {
                    return Utility.Fail("当前场景没有 LightingSettings，请在 Lighting 窗口中先创建。");
                }

                PropertyInfo propInfo = typeof(LightingSettings).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
                if (propInfo == null)
                {
                    return Utility.Fail($"在 LightingSettings 中找不到名为 '{propertyName}' 的属性。");
                }

                Type targetType = propInfo.PropertyType;
                object parsedValue;

                if (targetType == typeof(bool))
                {
                    parsedValue = bool.Parse(valueStr);
                }
                else if (targetType == typeof(int))
                {
                    parsedValue = int.Parse(valueStr);
                }
                else if (targetType == typeof(float))
                {
                    parsedValue = float.Parse(valueStr);
                }
                else if (targetType.IsEnum)
                {
                    parsedValue = Enum.Parse(targetType, valueStr, true);
                }
                else if (targetType == typeof(string))
                {
                    parsedValue = valueStr;
                }
                else
                {
                    return Utility.Fail($"不支持的属性类型: {targetType.Name}，仅支持 bool/int/float/枚举/string。");
                }

                Undo.RecordObject(settings, $"AI Set LightingSetting.{propertyName}");
                propInfo.SetValue(settings, parsedValue);
                EditorUtility.SetDirty(settings);

                return Utility.Success($"已将 LightingSettings.{propertyName} 设置为 {valueStr}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"设置 Lighting 参数失败: {e.Message}");
            }
        }
    }
}
