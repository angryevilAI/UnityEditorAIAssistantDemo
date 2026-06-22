using UnityEngine;
using Newtonsoft.Json.Linq;
using System;
using UnityEditor;
using System.Collections.Generic;
using System.Text;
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
                    return Utility.Fail("target参数错误，请输入正确的target参数");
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
                    if(obj == null) return Utility.Fail($"id为{id}的对象不存在");
                    if(!(obj is GameObject gameObject)) return Utility.Fail($"id为{id}的对象不是GameObject");
                    Renderer renderer = gameObject.GetComponent<Renderer>();
                    if (renderer == null)
                    {
                        return Utility.Fail($"{target}不存在Renderer组件");
                    }
                    mat = renderer.material;
                }

                if (mat == null)
                {
                    return Utility.Fail($"无法加载或找到目标材质: {target}");
                }

                // 构建确认信息
                StringBuilder confirmMsg = new StringBuilder();
                confirmMsg.AppendLine($"确定要修改材质 '{mat.name}' 吗？");
                confirmMsg.AppendLine();
                if (shaderName != null)
                    confirmMsg.AppendLine($"• 更换 Shader: {mat.shader?.name} -> {shaderName}");
                if (propertiesArray != null && propertiesArray.Count > 0)
                    confirmMsg.AppendLine($"• 修改 {propertiesArray.Count} 个属性");

                bool confirm = Utility.ShowConfirmDialog(
                    "AI 操作确认 - 修改材质",
                    confirmMsg.ToString(),
                    "确定修改",
                    "取消"
                );
                if (!confirm)
                    return Utility.Fail("用户取消了修改材质操作");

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
                        return Utility.Fail($"找不到名为 '{shaderName}' 的 Shader，请检查拼写或项目是否包含该 Shader。");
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
                            stringBuilder.Append($"{propName}解析失败或材质中没有该属性\n");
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
                                    stringBuilder.Append($"{typeStr}无法被正确解析为float值\n");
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
                                    stringBuilder.Append($"{typeStr}无法被正确解析为int值\n");
                                }
                                break;
                            case "vector":
                                try
                                {
                                    var vecArr = JArray.Parse(valueStr);
                                    if (vecArr.Count == 0 || vecArr.Count > 4)
                                    {
                                        stringBuilder.Append($"· 向量维度错误：属性 '{propName}' 的数组分量数量不合规，格式必须为 1~4 维的 JSON 数组。\n");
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
                                        stringBuilder.Append($"· 向量内部解析失败：属性 '{propName}' 的向量数组 '{valueStr}' 中包含无法被正确解析为合法浮点数的元素。\n");
                                    }
                                }
                                catch
                                {
                                    stringBuilder.Append($"· 向量语法错误：属性 '{propName}' 传入的值 '{valueStr}' 不是一个合法的 JSON 数组字符串。格式应当类似于 '[1.0, 0.5]'\n");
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
                                    stringBuilder.Append($"· 颜色解析失败：属性 '{propName}' 传入的颜色值 '{valueStr}' 不符合十六进制标准（格式应如 '#FF0000'）。\n");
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
                                    stringBuilder.Append($"· 纹理加载失败：在项目路径下找不到指定的贴图资产: '{valueStr}'，请确保路径以 'Assets/' 开头且包含正确后缀。\n");
                                }
                                break;
                            default:
                                stringBuilder.Append($"· 未知数据类型：不支持将材质属性指定为 '{typeStr}' 类型。\n");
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
                    return Utility.Success("材质修改成功！以下属性修改失败：\n" + stringBuilder);
                }
                else
                {
                    return Utility.Fail("材质未被修改，以下属性修改失败：\n" + stringBuilder);
                }
            }
            catch (Exception e)
            {
                return Utility.Fail($"修改材质时发生错误：{e.Message}\n{e.StackTrace}");
            }
        }
    }
}
