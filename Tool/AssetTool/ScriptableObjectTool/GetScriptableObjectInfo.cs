using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;

namespace UnityEditorAIAssistant.Tools
{
    public partial class ScriptableObjectTool
    {
        public string GetScriptableObjectInfo(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string path = argsJson["path"]?.ToString();

                if (string.IsNullOrEmpty(path))
                    return Utility.Fail("Parameter error: 'path' is required.");

                ScriptableObject so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (so == null)
                    return Utility.Fail($"Cannot find ScriptableObject at path: {path}");

                SerializedObject serializedObject = new SerializedObject(so);
                SerializedProperty prop = serializedObject.GetIterator();

                var result = new Dictionary<string, object>
                {
                    { "name", so.name },
                    { "type", so.GetType().Name },
                    { "path", path },
                    { "fields", new List<object>() }
                };

                var fields = (List<object>)result["fields"];

                // 遍历所有序列化字段
                bool enterChildren = true;
                while (prop.NextVisible(enterChildren))
                {
                    enterChildren = false;

                    if (prop.name == "m_Script") continue; // 跳过脚本引用

                    var fieldInfo = new Dictionary<string, object>
                    {
                        { "name", prop.name },
                        { "type", prop.propertyType.ToString() }
                    };

                    try
                    {
                        switch (prop.propertyType)
                        {
                            case SerializedPropertyType.String:
                                fieldInfo["value"] = prop.stringValue;
                                break;
                            case SerializedPropertyType.Integer:
                                fieldInfo["value"] = prop.intValue;
                                break;
                            case SerializedPropertyType.Float:
                                fieldInfo["value"] = prop.floatValue;
                                break;
                            case SerializedPropertyType.Boolean:
                                fieldInfo["value"] = prop.boolValue;
                                break;
                            case SerializedPropertyType.Vector2:
                                fieldInfo["value"] = $"({prop.vector2Value.x}, {prop.vector2Value.y})";
                                break;
                            case SerializedPropertyType.Vector3:
                                fieldInfo["value"] = $"({prop.vector3Value.x}, {prop.vector3Value.y}, {prop.vector3Value.z})";
                                break;
                            case SerializedPropertyType.Enum:
                                fieldInfo["value"] = $"{prop.enumValueIndex} ({prop.enumNames[prop.enumValueIndex]})";
                                break;
                            case SerializedPropertyType.ObjectReference:
                                fieldInfo["value"] = prop.objectReferenceValue != null
                                    ? $"{prop.objectReferenceValue.name} ({AssetDatabase.GetAssetPath(prop.objectReferenceValue)})"
                                    : "null";
                                break;
                            case SerializedPropertyType.ArraySize:
                                fieldInfo["value"] = prop.intValue;
                                break;
                            default:
                                fieldInfo["value"] = $"<{prop.propertyType}>" ;
                                break;
                        }
                    }
                    catch
                    {
                        fieldInfo["value"] = "<read failed>";
                    }

                    fields.Add(fieldInfo);
                }

                return Utility.Success(JsonConvert.SerializeObject(result, Formatting.Indented));
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error getting ScriptableObject info: {e.Message}");
            }
        }
    }
}
