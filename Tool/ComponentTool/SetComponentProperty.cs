using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Reflection;
using UnityEditor;
using UnityEditorAIAssistant.Localization;

namespace UnityEditorAIAssistant.Tools
{
    public partial class ComponentTool
    {
        public string SetComponentProperty(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("id") || !argsJson.ContainsKey("component") || !argsJson.ContainsKey("property") || !argsJson.ContainsKey("value"))
                {
                    return Utility.Fail("Parameter error: 'id' (GameObject ID), 'component' (component name), 'property' (property name), and 'value' (property value) are required.");
                }
                int id = int.Parse(argsJson["id"].ToString());
                string componentName = argsJson["component"].ToString();
                string propertyName = argsJson["property"].ToString();
                string valueStr = argsJson["value"].ToString();

                UnityEngine.Object obj = Utility.IdToObject(id);
                if (obj == null) return Utility.Fail($"Object with id {id} does not exist.");
                if(!(obj is GameObject gameObject)) return Utility.Fail($"Object with id {id} is not a GameObject.");

                Type compType = Utility.FindType(componentName);
                if (compType == null) return Utility.Fail("Component type does not exist.");

                Component comp = gameObject.GetComponent(compType);
                if (comp == null) return Utility.Fail("GameObject does not have this component.");

                BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
                PropertyInfo propInfo = compType.GetProperty(propertyName, flags);
                FieldInfo fieldInfo = compType.GetField(propertyName, flags);
                if (propInfo == null && fieldInfo == null)
                {
                    return Utility.Fail($"No public property or field named '{propertyName}' found in component {componentName}. Use GetComponentDetailedInfo first to check the correct variable name.");
                }
                Type targetType = propInfo != null ? propInfo.PropertyType : fieldInfo.FieldType;

                bool confirm = Utility.ShowConfirmDialog(_toolEnvironment,
                    LocalizationManager.Tr("dialog_component_set_property_title"),
                    LocalizationManager.TrFormat("dialog_component_set_property_msg", gameObject.name, componentName, propertyName) + "\n  Value: " + valueStr + "\n\n" +
                    LocalizationManager.Tr("dialog_ask_execute"),
                    LocalizationManager.Tr("btn_ok"),
                    LocalizationManager.Tr("btn_cancel")
                );
                if (!confirm)
                {
                    return Utility.Fail("User cancelled setting the component property.");
                }

                Undo.RecordObject(comp, $"AI modified component property: {propertyName}");
                object parsedValue = ParseValue(valueStr, targetType);

                if (propInfo != null)
                {
                    if (!propInfo.CanWrite) return Utility.Fail($"Property '{propertyName}' is read-only and cannot be modified.");
                    propInfo.SetValue(comp, parsedValue);
                }
                else
                {
                    fieldInfo.SetValue(comp, parsedValue);
                }

                EditorUtility.SetDirty(comp);
                return Utility.Success($"Successfully set '{gameObject.name}' {componentName}.{propertyName} to {valueStr}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"Failed to set component property: {e.Message}");
            }
        }

        private object ParseValue(string valueStr, Type targetType)
        {
            if (targetType == typeof(string)) return valueStr;
            if (targetType == typeof(int)) return int.Parse(valueStr);
            if (targetType == typeof(float)) return float.Parse(valueStr);
            if (targetType == typeof(bool)) return bool.Parse(valueStr);

            if (targetType.IsEnum) return Enum.Parse(targetType, valueStr, true);

            if (targetType == typeof(Vector3))
            {
                var arr = JArray.Parse(valueStr);
                return new Vector3((float)arr[0], (float)arr[1], (float)arr[2]);
            }
            if (targetType == typeof(Vector2))
            {
                var arr = JArray.Parse(valueStr);
                return new Vector2((float)arr[0], (float)arr[1]);
            }
            if (targetType == typeof(Color))
            {
                if (ColorUtility.TryParseHtmlString(valueStr, out Color color)) return color;

                var arr = JArray.Parse(valueStr);
                return new Color((float)arr[0], (float)arr[1], (float)arr[2], arr.Count > 3 ? (float)arr[3] : 1f);
            }

            return JsonConvert.DeserializeObject(valueStr, targetType);
        }
    }
}
