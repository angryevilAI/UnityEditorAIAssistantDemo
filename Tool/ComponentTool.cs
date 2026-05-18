using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Newtonsoft.Json;
using System;

namespace UnityEditorAIAssistant.Tools
{
    public static class ComponentTool
    {

        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            ToolRegister.AddSyncTool("AddComponent", "为指定游戏对象添加组件", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"gameObjectName", new ToolProperty(ToolType.String, "游戏对象的名称")},
                {"componentType", new ToolProperty(ToolType.String, "要添加的组件类型")}
            },
                required = new string[] { "gameObjectName", "componentType" }
            }
            , AddComponent);
        }
        private static string AddComponent(string args)
        {
            var argsJson = JsonConvert.DeserializeObject<Dictionary<string, string>>(args);
            try
            {
                var name = argsJson["gameObjectName"];
                var componentType = argsJson["componentType"];
                var obj = GameObject.Find(name);
                if (obj == null)
                {
                    return "游戏对象不存在";
                }
                Type targetType = ToolRegister.FindType(componentType);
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