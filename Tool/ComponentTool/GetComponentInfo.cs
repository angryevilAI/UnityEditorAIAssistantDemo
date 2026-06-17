using UnityEngine;
using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public partial class ComponentTool
    {
        public string GetComponentInfo(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("id") || !argsJson.ContainsKey("component"))
                {
                    return Utility.Fail("参数错误，必须包含 id (游戏对象ID) 和 component (组件名)");
                }
                int id = int.Parse(argsJson["id"].ToString());
                var componentName = argsJson["component"].ToString();
                UnityEngine.Object obj = Utility.IdToObject(id);
                if (obj == null) return Utility.Fail($"id为{id}的该对象不存在");
                if(!(obj is GameObject gameObject)) return Utility.Fail($"id为{id}的对象不是GameObject");

                Type compType = Utility.FindType(componentName);
                if (compType == null) return Utility.Fail("组件类型不存在");

                Component comp = gameObject.GetComponent(compType);
                if (comp == null) return Utility.Fail("该游戏对象不存在此组件");

                var result = new
                {
                    gameObjectName = gameObject.name,
                    component = componentName,
                    fields = new List<object>(),
                    properties = new List<object>(),
                    methods = new List<object>()
                };
                BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;

                FieldInfo[] fields = compType.GetFields(flags);
                foreach (var field in fields)
                {
                    result.fields.Add(new
                    {
                        name = field.Name,
                        type = field.FieldType.Name,
                        current_value = GetSafeValue(field, comp)
                    });
                }

                PropertyInfo[] properties = compType.GetProperties(flags);
                foreach (var prop in properties)
                {
                    if (prop.Name == "name" || prop.Name == "hideFlags") continue;
                    result.properties.Add(new
                    {
                        name = prop.Name,
                        type = prop.PropertyType.Name,
                        can_read = prop.CanRead,
                        can_write = prop.CanWrite,
                        current_value = GetSafeValue(prop, comp)
                    });
                }

                MethodInfo[] methods = compType.GetMethods(flags | BindingFlags.DeclaredOnly);
                foreach (var method in methods)
                {
                    if (method.IsSpecialName) continue;

                    var parameters = method.GetParameters().Select(p => new
                    {
                        param_name = p.Name,
                        param_type = p.ParameterType.Name
                    }).ToList();

                    result.methods.Add(new
                    {
                        method_name = method.Name,
                        return_type = method.ReturnType.Name,
                        parameters = parameters
                    });
                }
                return Utility.Success(JsonConvert.SerializeObject(result));
            }
            catch (Exception e)
            {
                return Utility.Fail("获取组件详细信息失败：" + e.Message);
            }
        }

        private string GetSafeValue(MemberInfo member, object obj)
        {
            try
            {
                if (member is FieldInfo field)
                {
                    object val = field.GetValue(obj);
                    return val != null ? val.ToString() : "null";
                }
                else if (member is PropertyInfo prop && prop.CanRead)
                {
                    object val = prop.GetValue(obj, null);
                    return val != null ? val.ToString() : "null";
                }
                return "unreadable";
            }
            catch
            {
                return "error_reading_value";
            }
        }
    }
}
