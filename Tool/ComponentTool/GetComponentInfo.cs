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
                    return Utility.Fail("Parameter error: 'id' (GameObject ID) and 'component' (component name) are required.");
                }
                int id = int.Parse(argsJson["id"].ToString());
                var componentName = argsJson["component"].ToString();
                UnityEngine.Object obj = Utility.IdToObject(id);
                if (obj == null) return Utility.Fail($"Object with id {id} does not exist.");
                if(!(obj is GameObject gameObject)) return Utility.Fail($"Object with id {id} is not a GameObject.");

                Type compType = Utility.FindType(componentName);
                if (compType == null) return Utility.Fail("Component type does not exist.");

                Component comp = gameObject.GetComponent(compType);
                if (comp == null) return Utility.Fail("GameObject does not have this component.");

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
                return Utility.Fail("Failed to get component details: " + e.Message);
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
