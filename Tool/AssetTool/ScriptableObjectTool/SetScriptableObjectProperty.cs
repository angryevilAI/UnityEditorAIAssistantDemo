using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;
using System.Text.RegularExpressions;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class ScriptableObjectTool
    {
        public string SetScriptableObjectProperty(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                string path = argsJson["path"]?.ToString();
                string propertyName = argsJson["property"]?.ToString();
                string valueStr = argsJson["value"]?.ToString();
                string valueType = argsJson["type"]?.ToString() ?? "string";

                if (string.IsNullOrEmpty(path))
                    return Utility.Fail("Parameter error: 'path' is required.");
                if (string.IsNullOrEmpty(propertyName))
                    return Utility.Fail("Parameter error: 'property' is required.");
                if (valueStr == null)
                    return Utility.Fail("Parameter error: 'value' is required.");

                ScriptableObject so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (so == null)
                    return Utility.Fail($"Cannot find ScriptableObject at path: {path}");

                bool confirm = Utility.ShowConfirmDialog(
                    "AI Operation Confirmation - Set ScriptableObject Property",
                    $"Are you sure you want to modify this field?\n\nAsset: {path}\nProperty: {propertyName}\nType: {valueType}\nValue: {valueStr}",
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                    return Utility.Fail("User cancelled the operation.");

                SerializedObject serializedObject = new SerializedObject(so);

                // 转换数组路径格式：missionPhases[0].xxx → missionPhases.Array.data[0].xxx
                string convertedPath = ConvertArrayPath(propertyName);

                Undo.RecordObject(so, $"AI Set {propertyName}");

                // 如果是 array 类型，设置数组大小
                if (valueType.ToLower() == "array")
                {
                    SerializedProperty arrayProp = serializedObject.FindProperty(convertedPath);
                    if (arrayProp == null)
                        return Utility.Fail($"Cannot find array property '{propertyName}' in {so.name}.");

                    if (!arrayProp.isArray)
                        return Utility.Fail($"'{propertyName}' is not an array type.");

                    if (!int.TryParse(valueStr, out int arraySize))
                        return Utility.Fail($"Cannot parse '{valueStr}' as array size (integer).");

                    if (arraySize < 0)
                        return Utility.Fail("Array size cannot be negative.");

                    arrayProp.ClearArray();
                    for (int i = 0; i < arraySize; i++)
                        arrayProp.InsertArrayElementAtIndex(i);

                    serializedObject.ApplyModifiedProperties();
                    EditorUtility.SetDirty(so);
                    AssetDatabase.SaveAssets();
                    AssetTool.AssetModificationTracker.MarkAssetModified();

                    return Utility.Success($"Successfully set '{so.name}.{propertyName}' array size to {arraySize}.");
                }

                // 普通字段或数组元素
                SerializedProperty prop = serializedObject.FindProperty(convertedPath);
                if (prop == null)
                    return Utility.Fail($"Cannot find property '{propertyName}' in {so.name}. Check the field name.");

                switch (valueType.ToLower())
                {
                    case "string":
                        prop.stringValue = valueStr;
                        break;

                    case "int":
                        if (!int.TryParse(valueStr, out int intVal))
                            return Utility.Fail($"Cannot parse '{valueStr}' as int.");
                        prop.intValue = intVal;
                        break;

                    case "float":
                        if (!float.TryParse(valueStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float floatVal))
                            return Utility.Fail($"Cannot parse '{valueStr}' as float.");
                        prop.floatValue = floatVal;
                        break;

                    case "bool":
                        if (!bool.TryParse(valueStr, out bool boolVal))
                            return Utility.Fail($"Cannot parse '{valueStr}' as bool. Use 'true' or 'false'.");
                        prop.boolValue = boolVal;
                        break;

                    case "vector3":
                        try
                        {
                            var arr = JArray.Parse(valueStr);
                            if (arr.Count != 3)
                                return Utility.Fail("Vector3 requires exactly 3 values, e.g. '[1.0, 2.0, 3.0]'.");
                            prop.vector3Value = new Vector3(
                                (float)arr[0], (float)arr[1], (float)arr[2]);
                        }
                        catch
                        {
                            return Utility.Fail($"Cannot parse '{valueStr}' as Vector3. Format: '[x, y, z]'.");
                        }
                        break;

                    case "vector2":
                        try
                        {
                            var arr2 = JArray.Parse(valueStr);
                            if (arr2.Count != 2)
                                return Utility.Fail("Vector2 requires exactly 2 values, e.g. '[1.0, 2.0]'.");
                            prop.vector2Value = new Vector2((float)arr2[0], (float)arr2[1]);
                        }
                        catch
                        {
                            return Utility.Fail($"Cannot parse '{valueStr}' as Vector2. Format: '[x, y]'.");
                        }
                        break;
                    case "enum":
                        if (prop.propertyType == SerializedPropertyType.Enum)
                        {
                            string[] enumNames = prop.enumNames;
                            int matchIndex = -1;
                            for (int i = 0; i < enumNames.Length; i++)
                            {
                                if (string.Equals(enumNames[i], valueStr, StringComparison.OrdinalIgnoreCase))
                                {
                                    matchIndex = i;
                                    break;
                                }
                            }

                            if (matchIndex >= 0)
                            {
                                prop.enumValueIndex = matchIndex;
                            }
                            else if (int.TryParse(valueStr, out int enumIntValue))
                            {
                                prop.intValue = enumIntValue;
                            }
                            else
                            {
                                return Utility.Fail($"Cannot parse '{valueStr}' as enum value for {propertyName}.");
                            }
                        }
                        else
                        {
                            return Utility.Fail($"'{propertyName}' is not an enum type.");
                        }
                        break;

                    case "object":
                        if (prop.propertyType != SerializedPropertyType.ObjectReference)
                            return Utility.Fail($"'{propertyName}' is not an object reference type.");

                        if (string.IsNullOrEmpty(valueStr))
                        {
                            prop.objectReferenceValue = null;
                        }
                        else
                        {
                            UnityEngine.Object refObj = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(valueStr);
                            if (refObj == null)
                                return Utility.Fail($"Cannot find asset at path: {valueStr}");
                            prop.objectReferenceValue = refObj;
                        }
                        break;

                    default:
                        return Utility.Fail($"Unsupported type '{valueType}'. Supported: string, int, float, bool, vector2, vector3, enum, object, array.");
                }

                serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(so);
                AssetDatabase.SaveAssets();

                AssetTool.AssetModificationTracker.MarkAssetModified();

                return Utility.Success($"Successfully set '{so.name}.{propertyName}' to '{valueStr}' (type: {valueType}).");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Error setting ScriptableObject property: {e.Message}");
            }
        }

        /// <summary>
        /// 将友好的数组路径格式转换为 Unity SerializedProperty 路径格式
        /// asset[0].field → asset.Array.data[0].field
        /// asset[0] → asset.Array.data[0]
        /// </summary>
        private string ConvertArrayPath(string propertyPath)
        {
            // 如果已经包含 Array.data 格式，说明已经是标准路径，直接返回
            if (propertyPath.Contains("Array.data"))
                return propertyPath;

            // 转换 [index] → .Array.data[index]
            return Regex.Replace(propertyPath, @"\[(\d+)\]", ".Array.data[$1]");
        }
    }
}
