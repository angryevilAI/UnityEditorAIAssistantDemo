using UnityEngine;
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
namespace UnityEditorAIAssistant.Tools
{
    public static partial class ComponentTool
    {
        private static string AddComponent(string args)
        {
            var argsJson = JsonConvert.DeserializeObject<Dictionary<string, string>>(args);
            try
            {
                var name = argsJson["name"];
                var componentType = argsJson["component"];
                var obj = GameObject.Find(name);
                if (obj == null)
                {
                    return "游戏对象不存在";
                }
                Type targetType = ComponentTool.FindType(componentType);
                if (targetType == null)
                {
                    return "组件类型不存在";
                }
                var component = obj.AddComponent(targetType);
                return "成功为游戏对象添加组件：" + component.GetType().Name;
            }
            catch (Exception e)
            {
                return "添加组件失败：" + e.Message;
            }
        }
    }
}