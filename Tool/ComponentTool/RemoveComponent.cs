using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using UnityEditor;
namespace UnityEditorAIAssistant.Tools
{
    public static partial class ComponentTool
    {
        public static string RemoveComponent(string args)
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("name") || !argsJson.ContainsKey("component"))
            {
                return "参数错误，必须包含 name (游戏对象名) 和 component (组件名)";
            }
            var name = argsJson["name"].ToString();
            var type = argsJson["component"].ToString();
            if (String.IsNullOrEmpty(name)) return "游戏对象名称参数错误";
            if (String.IsNullOrEmpty(type)) return "组件类型参数错误";

            GameObject gameObject = GameObject.Find(name);
            if (gameObject == null) return "游戏对象不存在";

            Type targetType = ComponentTool.FindType(type);
            if (targetType == null) return "组件类型不存在";

            Component component = gameObject.GetComponent(type);
            if (component == null) return "游戏对象不存在该组件";
            if (component is Transform)
            {
                return "安全限制：不能删除游戏对象的 Transform 核心组件";
            }

            bool confirm = EditorUtility.DisplayDialog(
                "AI 操作确认",
                $"AI 助手请求删除'{name}'中的组件: '{type}' \n\n你确定要删除它吗？",
                "确定删除",
                "取消"
            );
            if (!confirm)
            {
                return "用户在弹窗中取消了删除操作";
            }
            try
            {
                Undo.DestroyObjectImmediate(component);
                return "成功删除组件";
            }
            catch (System.Exception e)
            {
                return "删除组件失败：" + e.Message;
            }
        }
    }
}