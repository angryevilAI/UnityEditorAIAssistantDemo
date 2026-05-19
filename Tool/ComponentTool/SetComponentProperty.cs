using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Reflection;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class ComponentTool
    {
        public static string SetComponentProperty(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("name") || !argsJson.ContainsKey("component") || !argsJson.ContainsKey("property") || !argsJson.ContainsKey("value"))
                {
                    return "参数错误，必须包含 name (游戏对象名)、component (组件名)、property (属性名) 和 value (属性值)";
                }
                string name = argsJson["name"].ToString();
                string componentName = argsJson["component"].ToString();
                string propertyName = argsJson["property"].ToString();
                string valueStr = argsJson["value"].ToString();

                GameObject obj = GameObject.Find(name);
                if (obj == null) return "游戏对象不存在";

                Type compType = ComponentTool.FindType(componentName);
                if (compType == null) return "组件类型不存在";

                Component comp = obj.GetComponent(compType);
                if (comp == null) return "该游戏对象不存在此组件";

                BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
                PropertyInfo propInfo = compType.GetProperty(propertyName, flags);
                FieldInfo fieldInfo = compType.GetField(propertyName, flags);
                if (propInfo == null && fieldInfo == null)
                {
                    return $"在组件 {componentName} 中找不到名为 '{propertyName}' 的公开属性或字段。请先使用 GetComponentDetailedInfo 工具查询正确的变量名。";
                }
                Type targetType = propInfo != null ? propInfo.PropertyType : fieldInfo.FieldType;

                Undo.RecordObject(comp, $"AI 修改组件属性: {propertyName}");
                object parsedValue = ParseValue(valueStr, targetType);

                if (propInfo != null)
                {
                    if (!propInfo.CanWrite) return $"属性 '{propertyName}' 是只读的，无法修改";
                    propInfo.SetValue(comp, parsedValue);
                }
                else
                {
                    fieldInfo.SetValue(comp, parsedValue);
                }

                EditorUtility.SetDirty(comp); // 标记为脏数据，确保场景可以被保存
                return $"成功将 '{name}' 的 {componentName}.{propertyName} 修改为了 {valueStr}";
            }
            catch (Exception e)
            {
                return $"修改组件属性失败: {e.Message}";
            }
        }

        private static object ParseValue(string valueStr, Type targetType)
        {
            // 基础类型
            if (targetType == typeof(string)) return valueStr;
            if (targetType == typeof(int)) return int.Parse(valueStr);
            if (targetType == typeof(float)) return float.Parse(valueStr);
            if (targetType == typeof(bool)) return bool.Parse(valueStr);

            // 枚举类型 (比如 LightType.Directional)
            if (targetType.IsEnum) return Enum.Parse(targetType, valueStr, true);

            // Unity 常见数学结构体（AI 通常会把它们输出成 JSON 数组，例如 "[1.0, 2.0, 3.0]"）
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
                // 支持 Hex 颜色 (例如 "#FF0000")
                if (ColorUtility.TryParseHtmlString(valueStr, out Color color)) return color;

                // 也支持 RGBA 数组 (例如 "[1, 0, 0, 1]")
                var arr = JArray.Parse(valueStr);
                return new Color((float)arr[0], (float)arr[1], (float)arr[2], arr.Count > 3 ? (float)arr[3] : 1f);
            }

            // 其他复杂类型尝试用 JSON 反序列化兜底
            return JsonConvert.DeserializeObject(valueStr, targetType);
        }
    }
}