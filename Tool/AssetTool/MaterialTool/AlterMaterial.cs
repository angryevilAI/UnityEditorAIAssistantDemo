using UnityEngine;
using Newtonsoft.Json.Linq;
using System;
using UnityEditor;
using System.Collections.Generic;
using System.Text;
using UnityEditorAIAssistant.Localization;
namespace UnityEditorAIAssistant.Tools
{
    public partial class AssetTool
    {
        public string AlterMaterial(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string target = argsJson["target"].ToString();

                if (String.IsNullOrEmpty(target))
                {
                    return Utility.Fail("Target parameter error: target is required.");
                }

                string shaderName = null;
                if (argsJson.ContainsKey("shader"))
                {
                    shaderName = argsJson["shader"].ToString();
                }
                var propertiesArray = argsJson["properties"] as JArray;
                Material mat = null;

                if (target.StartsWith("Assets/") && target.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    mat = AssetDatabase.LoadAssetAtPath<Material>(target);
                }
                else
                {
                    int id = int.Parse(target);
                    UnityEngine.Object obj = Utility.IdToObject(id);
                    if(obj == null) return Utility.Fail($"Object with id {id} does not exist.");
                    if(!(obj is GameObject gameObject)) return Utility.Fail($"Object with id {id} is not a GameObject.");
                    Renderer renderer = gameObject.GetComponent<Renderer>();
                    if (renderer == null)
                    {
                        return Utility.Fail($"{target} has no Renderer component.");
                    }
                    mat = renderer.material;
                }

                if (mat == null)
                {
                    return Utility.Fail($"Cannot load or find target material: {target}");
                }

                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine(string.Format(LocalizationManager.Tr("dialog_asset_alter_material_msg"), mat.name));
                confirmMsg.AppendLine();
                if (shaderName != null)
                    confirmMsg.AppendLine($" Shader: {mat.shader?.name} -> {shaderName}");
                if (propertiesArray != null && propertiesArray.Count > 0)
                    confirmMsg.AppendLine($" {propertiesArray.Count} properties to modify.");

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_asset_alter_material_title"),
                    confirmMsg.ToString(),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                    return Utility.Fail("User cancelled the alter material operation.");

                Undo.RecordObject(mat, "AI Alter Material");
                bool isModified = false;

                if (shaderName != null)
                {
                    Shader shader = Shader.Find(shaderName);
                    if (shader != null)
                    {
                        mat.shader = shader;
                        isModified = true;
                    }
                    else
                    {
                        return Utility.Fail($"Shader '{shaderName}' not found. Check spelling or confirm the shader is in the project.");
                    }
                }

                StringBuilder stringBuilder = new StringBuilder();

                if (propertiesArray != null && propertiesArray.Count > 0)
                {
                    foreach (var propToken in propertiesArray)
                    {
                        var propObj = propToken as JObject;
                        if (propObj == null) continue;

                        string propName = propObj["property"]?.ToString();
                        string typeStr = propObj["type"]?.ToString().ToLower();
                        string valueStr = propObj["value"]?.ToString();
                        if (string.IsNullOrEmpty(propName) || !mat.HasProperty(propName))
                        {
                            stringBuilder.Append($"{propName} parsing failed or material does not have this property.\n");
                            continue;
                        }
                        switch (typeStr)
                        {
                            case "float":
                                if (float.TryParse(valueStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float valueFloat))
                                {
                                    mat.SetFloat(propName, valueFloat);
                                    isModified = true;
                                }
                                else
                                {
                                    stringBuilder.Append($"{typeStr} could not be parsed as a float value.\n");
                                }
                                break;
                            case "int":
                                if (int.TryParse(valueStr, out int valueInt))
                                {
#if UNITY_2021_1_OR_NEWER
                                    mat.SetInteger(propName, valueInt);
#else
                                    mat.SetInt(propName, valueInt);
#endif
                                    isModified = true;
                                }
                                else
                                {
                                    stringBuilder.Append($"{typeStr} could not be parsed as an int value.\n");
                                }
                                break;
                            case "vector":
                                try
                                {
                                    var vecArr = JArray.Parse(valueStr);
                                    if (vecArr.Count == 0 || vecArr.Count > 4)
                                    {
                                        stringBuilder.Append($"\u00b7 Vector dimension error: property '{propName}' has invalid component count. Format must be a 1-4 dimensional JSON array.\n");
                                        continue;
                                    }
                                    List<float> components = new List<float>();
                                    bool vecParseSuccess = true;

                                    foreach (var comp in vecArr)
                                    {
                                        if (float.TryParse(comp.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float compVal))
                                        {
                                            components.Add(compVal);
                                        }
                                        else
                                        {
                                            vecParseSuccess = false;
                                            break;
                                        }
                                    }

                                    if (vecParseSuccess)
                                    {
                                        float x = components.Count > 0 ? components[0] : 0f;
                                        float y = components.Count > 1 ? components[1] : 0f;
                                        float z = components.Count > 2 ? components[2] : 0f;
                                        float w = components.Count > 3 ? components[3] : 0f;

                                        mat.SetVector(propName, new Vector4(x, y, z, w));
                                    }
                                    else
                                    {
                                        stringBuilder.Append($"\u00b7 Vector parse failure: property '{propName}' vector '{valueStr}' contains non-parseable elements.\n");
                                    }
                                }
                                catch
                                {
                                    stringBuilder.Append($"\u00b7 Vector syntax error: property '{propName}' value '{valueStr}' is not a valid JSON array. Format should be like '[1.0, 0.5]'.\n");
                                }
                                break;
                            case "color":
                                if (ColorUtility.TryParseHtmlString(valueStr, out Color parsedColor))
                                {
                                    mat.SetColor(propName, parsedColor);
                                    isModified = true;
                                }
                                else
                                {
                                    stringBuilder.Append($"\u00b7 Color parse failure: property '{propName}' value '{valueStr}' is not a valid hex color (format should be like '#FF0000').\n");
                                }
                                break;
                            case "texture":
                                Texture texture = AssetDatabase.LoadAssetAtPath<Texture>(valueStr);
                                if (texture != null)
                                {
                                    mat.SetTexture(propName, texture);
                                    isModified = true;
                                }
                                else
                                {
                                    stringBuilder.Append($"\u00b7 Texture load failure: cannot find texture at '{valueStr}'. Ensure the path starts with 'Assets/' and has the correct extension.\n");
                                }
                                break;
                            default:
                                stringBuilder.Append($"\u00b7 Unknown data type: '{typeStr}' is not supported for material properties.\n");
                                break;
                        }
                    }
                }

                if (isModified)
                {
                    EditorUtility.SetDirty(mat);
                    if (AssetDatabase.Contains(mat))
                    {
                        AssetDatabase.SaveAssets();
                    }
                    return Utility.Success("Material modified successfully! The following properties failed:\n" + stringBuilder);
                }
                else
                {
                    return Utility.Fail("Material was not modified. The following properties failed:\n" + stringBuilder);
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error modifying material: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}
