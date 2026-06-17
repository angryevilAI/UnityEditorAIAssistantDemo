using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using UnityEditor;
namespace UnityEditorAIAssistant.Tools
{
    public partial class ComponentTool
    {
        public string RemoveComponent(string args)
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("id") || !argsJson.ContainsKey("component"))
            {
                return Utility.Fail("参数错误，必须包含 id (游戏对象ID) 和 component (组件名)");
            }
            int id = int.Parse(argsJson["id"].ToString());
            var type = argsJson["component"].ToString();
            UnityEngine.Object obj = Utility.IdToObject(id);
            if(obj == null) return Utility.Fail($"id为{id}的对象不存在");
            if(!(obj is GameObject gameObject)) return Utility.Fail($"id为{id}的对象不是GameObject");
            if (String.IsNullOrEmpty(type)) return Utility.Fail("组件类型参数错误");

            Type targetType = Utility.FindType(type);
            if (targetType == null) return Utility.Fail("组件类型不存在");

            Component component = gameObject.GetComponent(type);
            if (component == null) return Utility.Fail("游戏对象不存在该组件");
            if (component is Transform)
            {
                return Utility.Fail("安全限制：不能删除游戏对象的 Transform 核心组件");
            }

            bool confirm = EditorUtility.DisplayDialog(
                "AI 操作确认",
                $"AI 助手请求删除'{gameObject.name}'中的组件: '{type}' \n\n你确定要删除它吗？",
                "确定删除",
                "取消"
            );
            if (!confirm)
            {
                return Utility.Fail("用户在弹窗中取消了删除操作");
            }
            try
            {
                Undo.DestroyObjectImmediate(component);
                return Utility.Success("成功删除组件");
            }
            catch (System.Exception e)
            {
                return Utility.Fail("删除组件失败：" + e.Message);
            }
        }
    }
}
