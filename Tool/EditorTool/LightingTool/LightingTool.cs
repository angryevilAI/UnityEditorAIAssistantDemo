using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public class LightingTool : IToolProvider
    {
        private IToolEnvironment _toolEnvironment;
        public void RegisterTools(ToolRegister toolRegister)
        {
            _toolEnvironment = toolRegister.ToolEnvironment;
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
                    progress = isRunning ? Math.Round(progress * 100, 1) + "%" : "None"
                };

                return Utility.Success(Newtonsoft.Json.JsonConvert.SerializeObject(status));
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to get lighting status: {e.Message}");
            }
        }

        public string BakeLighting(string args)
        {
            try
            {
                if (Lightmapping.isRunning)
                {
                    return Utility.Fail("Light baking is already in progress.");
                }

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_lighting_bake_title"),
                    LocalizationManager.Tr("dialog_lighting_bake_msg"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                {
                    return Utility.Fail("User cancelled the bake operation.");
                }

                Lightmapping.BakeAsync();
                return Utility.Success("Started asynchronous light baking.");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to start baking: {e.Message}");
            }
        }

        public string CancelLightingBake(string args)
        {
            try
            {
                if (!Lightmapping.isRunning)
                {
                    return Utility.Fail("No baking is currently in progress.");
                }

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_lighting_bake_title"),
                    LocalizationManager.Tr("dialog_lighting_cancel_bake_msg"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                {
                    return Utility.Fail("User cancelled canceling the bake.");
                }

                Lightmapping.Cancel();
                return Utility.Success("Cancelled light baking.");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to cancel baking: {e.Message}");
            }
        }

        public string ClearLightingData(string args)
        {
            try
            {
                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_lighting_bake_title"),
                    LocalizationManager.Tr("dialog_lighting_clear_msg"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                {
                    return Utility.Fail("User cancelled clearing lightmap data.");
                }

                Lightmapping.Clear();
                return Utility.Success("Cleared lightmap data for the current scene.");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to clear lighting data: {e.Message}");
            }
        }

        public string OpenLightingWindow(string args)
        {
            try
            {
                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_lighting_bake_title"),
                    LocalizationManager.Tr("dialog_lighting_open_msg"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                {
                    return Utility.Fail("User cancelled opening the Lighting window.");
                }

                EditorApplication.ExecuteMenuItem("Window/Rendering/Lighting");
                return Utility.Success("Opened Lighting window.");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to open Lighting window: {e.Message}");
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
                    return Utility.Fail("Parameter error: 'property' and 'value' are required.");
                }

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_lighting_bake_title"),
                    LocalizationManager.TrFormat("dialog_lighting_set_msg", propertyName, valueStr),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );

                if (!confirm)
                {
                    return Utility.Fail("User cancelled setting the lighting parameter.");
                }

                var settings = Lightmapping.lightingSettings;
                if (settings == null)
                {
                    return Utility.Fail("Current scene has no LightingSettings. Please create one in the Lighting window first.");
                }

                PropertyInfo propInfo = typeof(LightingSettings).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
                if (propInfo == null)
                {
                    return Utility.Fail($"Cannot find property '{propertyName}' in LightingSettings.");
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
                    return Utility.Fail($"Unsupported property type: {targetType.Name}. Supported: bool/int/float/enum/string.");
                }

                Undo.RecordObject(settings, $"AI Set LightingSetting.{propertyName}");
                propInfo.SetValue(settings, parsedValue);
                EditorUtility.SetDirty(settings);

                return Utility.Success($"Set LightingSettings.{propertyName} to {valueStr}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to set lighting parameter: {e.Message}");
            }
        }
    }
}
