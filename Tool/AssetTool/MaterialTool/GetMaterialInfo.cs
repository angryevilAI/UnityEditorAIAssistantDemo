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
        public string GetMaterialInfo(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string target = argsJson["target"]?.ToString();

                if (string.IsNullOrEmpty(target))
                    return Utility.Fail("Please provide a 'target' parameter (material asset path or scene GameObject ID).");

                Material mat = null;
                string sourceDesc = "";
                int? sourceObjectId = null;

                if (target.StartsWith("Assets/") && target.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    mat = AssetDatabase.LoadAssetAtPath<Material>(target);
                    if (mat == null)
                        return Utility.Fail($"Material not found: {target}");
                    sourceDesc = $"Material asset path: {target}";
                }
                else
                {
                    if (!int.TryParse(target, out int id))
                        return Utility.Fail("Target parameter format error: provide a material asset path (e.g. 'Assets/MyMat.mat') or a scene GameObject ID.");

                    UnityEngine.Object obj = Utility.IdToObject(id);
                    if (obj == null)
                        return Utility.Fail($"Object with id {id} does not exist.");
                    if (!(obj is GameObject gameObject))
                        return Utility.Fail($"Object with id {id} is not a GameObject.");

                    Renderer renderer = gameObject.GetComponent<Renderer>();
                    if (renderer == null)
                        return Utility.Fail($"GameObject '{gameObject.name}' has no Renderer component.");

                    mat = renderer.sharedMaterial;
                    if (mat == null)
                        return Utility.Fail($"GameObject '{gameObject.name}' has no material on its Renderer.");

                    sourceObjectId = id;
                    sourceDesc = $"Scene object: {gameObject.name} (ID: {id})";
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
                return Utility.Fail($"Error getting material info: {e.Message}");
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
                    propInfo["value"] = "<fetch failed>";
                }

                properties.Add(propInfo);
            }

            return properties;
        }
    }
}
