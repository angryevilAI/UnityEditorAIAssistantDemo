using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        /// <summary>
        /// 获取材质信息，支持场景物体上的材质或项目中的材质资产。
        /// target 参数说明：
        ///   - 以 "Assets/" 开头且以 ".mat" 结尾：视为材质资产路径
        ///   - 否则：视为场景游戏对象 ID
        /// </summary>
        public string GetMaterialInfo(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string target = argsJson["target"]?.ToString();

                if (string.IsNullOrEmpty(target))
                    return Utility.Fail("请提供 target 参数（材质资产路径 或 场景游戏对象ID）");

                Material mat = null;
                string sourceDesc = "";
                int? sourceObjectId = null;

                if (target.StartsWith("Assets/") && target.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    mat = AssetDatabase.LoadAssetAtPath<Material>(target);
                    if (mat == null)
                        return Utility.Fail($"找不到材质资产: {target}");
                    sourceDesc = $"材质资产路径: {target}";
                }
                else
                {
                    if (!int.TryParse(target, out int id))
                        return Utility.Fail("target 参数格式错误：请传入材质资产路径（如 'Assets/MyMat.mat'）或场景游戏对象 ID");

                    UnityEngine.Object obj = Utility.IdToObject(id);
                    if (obj == null)
                        return Utility.Fail($"id 为 {id} 的对象不存在");
                    if (!(obj is GameObject gameObject))
                        return Utility.Fail($"id 为 {id} 的对象不是 GameObject");

                    Renderer renderer = gameObject.GetComponent<Renderer>();
                    if (renderer == null)
                        return Utility.Fail($"GameObject '{gameObject.name}' 上没有 Renderer 组件");

                    mat = renderer.sharedMaterial;
                    if (mat == null)
                        return Utility.Fail($"GameObject '{gameObject.name}' 的 Renderer 上没有材质");

                    sourceObjectId = id;
                    sourceDesc = $"场景物体: {gameObject.name} (ID: {id})";
                }

                var info = new Dictionary<string, object>
                {
                    { "name", mat.name },
                    { "shader", mat.shader != null ? mat.shader.name : "None" },
                    { "source", sourceDesc },
                    { "is_asset", target.StartsWith("Assets/") },
                    { "properties", GetMaterialProperties(mat) }
                };

                if (sourceObjectId.HasValue)
                {
                    info["game_object_id"] = sourceObjectId.Value;
                }

                return Utility.Success(JsonConvert.SerializeObject(info, Formatting.Indented));
            }
            catch (Exception e)
            {
                return Utility.Fail($"获取材质信息时发生错误：{e.Message}");
            }
        }

        private List<object> GetMaterialProperties(Material mat)
        {
            var properties = new List<object>();

            if (mat == null || mat.shader == null)
                return properties;

            Shader shader = mat.shader;
            int propertyCount = shader.GetPropertyCount();

            for (int i = 0; i < propertyCount; i++)
            {
                string propName = shader.GetPropertyName(i);
                string propDesc = shader.GetPropertyDescription(i);
                ShaderPropertyType propType = shader.GetPropertyType(i);

                if (string.IsNullOrEmpty(propName))
                    continue;

                if (!mat.HasProperty(propName))
                    continue;

                var propInfo = new Dictionary<string, object>
                {
                    { "name", propName },
                    { "description", propDesc },
                    { "type", propType.ToString() }
                };

                try
                {
                    switch (propType)
                    {
                        case ShaderPropertyType.Color:
                            Color color = mat.GetColor(propName);
                            propInfo["value"] = "#" + ColorUtility.ToHtmlStringRGBA(color);
                            break;

                        case ShaderPropertyType.Vector:
                            Vector4 vector = mat.GetVector(propName);
                            propInfo["value"] = $"({vector.x}, {vector.y}, {vector.z}, {vector.w})";
                            break;

                        case ShaderPropertyType.Float:
                        case ShaderPropertyType.Range:
                            float floatVal = mat.GetFloat(propName);
                            propInfo["value"] = floatVal;
                            if (propType == ShaderPropertyType.Range)
                            {
                                Vector2 range = shader.GetPropertyRangeLimits(i);
                                propInfo["range"] = new { min = range.x, max = range.y };
                            }
                            break;

                        case ShaderPropertyType.Texture:
                            Texture tex = mat.GetTexture(propName);
                            if (tex != null)
                            {
                                string texPath = AssetDatabase.GetAssetPath(tex);
                                propInfo["value"] = !string.IsNullOrEmpty(texPath) ? texPath : tex.name;
                                propInfo["texture_type"] = tex.GetType().Name;
                                
                                Vector2 offset = mat.GetTextureOffset(propName);
                                Vector2 scale = mat.GetTextureScale(propName);
                                if (offset != Vector2.zero || scale != Vector2.one)
                                {
                                    propInfo["offset"] = $"({offset.x}, {offset.y})";
                                    propInfo["scale"] = $"({scale.x}, {scale.y})";
                                }
                            }
                            else
                            {
                                propInfo["value"] = null;
                            }
                            break;
#if UNITY_2021_2_OR_NEWER
                        case ShaderPropertyType.Int:
                            int intVal = mat.GetInteger(propName);
                            propInfo["value"] = intVal;
                            break;
#endif
                    }
                }
                catch
                {
                    propInfo["value"] = "<获取失败>";
                }

                properties.Add(propInfo);
            }

            return properties;
        }
    }
}
