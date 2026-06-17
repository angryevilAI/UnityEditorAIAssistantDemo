using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Reflection;
using UnityEditor;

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
                    return Utility.Fail("参数错误，必须包含 id (游戏对象ID)、component (组件名)、property (属性名) 和 value (属性值)");
                }
                int id = int.Parse(argsJson["id"].ToString());
                string componentName = argsJson["component"].ToString();
                string propertyName = argsJson["property"].ToString();
                string valueStr = argsJson["value"].ToString();

                UnityEngine.Object obj = Utility.IdToObject(id);
                if (obj == null) return Utility.Fail($"id为{id}的对象不存在");
                if(!(obj is GameObject gameObject)) return Utility.Fail($"id为{id}的对象不是GameObject");

                Type compType = Utility.FindType(componentName);
                if (compType == null) return Utility.Fail("组件类型不存在");

                Component comp = gameObject.GetComponent(compType);
                if (comp == null) return Utility.Fail("该游戏对象不存在此组件");

                BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
                PropertyInfo propInfo = compType.GetProperty(propertyName, flags);
                FieldInfo fieldInfo = compType.GetField(propertyName, flags);
                if (propInfo == null && fieldInfo == null)
                {
                    return Utility.Fail($"在组件 {componentName} 中找不到名为 '{propertyName}' 的公开属性或字段。请先使用 GetComponentDetailedInfo 工具查询正确的变量名。");
                }
                Type targetType = propInfo != null ? propInfo.PropertyType : fieldInfo.FieldType;

                Undo.RecordObject(comp, $"AI 修改组件属性: {propertyName}");
                object parsedValue = ParseValue(valueStr, targetType);

                if (propInfo != null)
                {
                    if (!propInfo.CanWrite) return Utility.Fail($"属性 '{propertyName}' 是只读的，无法修改");
                    propInfo.SetValue(comp, parsedValue);
                }
                else
                {
                    fieldInfo.SetValue(comp, parsedValue);
                }

                EditorUtility.SetDirty(comp);
                return Utility.Success($"成功将 '{gameObject.name}' 的 {componentName}.{propertyName} 修改为了 {valueStr}");
            }
            catch (Exception e)
            {
                return Utility.Fail($"修改组件属性失败: {e.Message}");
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
