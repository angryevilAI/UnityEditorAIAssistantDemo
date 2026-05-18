using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class SceneTool
    {
        private static string DeleteGameObject(string args)
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("name"))
            {
                return "游戏对象名称参数错误";
            }
            var name = argsJson["name"].ToString();
            var obj = GameObject.Find(name);
            if (obj == null)
            {
                return "游戏对象不存在";
            }
            bool confirm = EditorUtility.DisplayDialog(
                "AI 操作确认",
                $"AI 助手请求删除游戏对象: '{name}'\n\n你确定要删除它吗？",
                "确定删除",
                "取消"
            );
            // 如果用户点击了“取消”，则拦截操作并返回提示给大模型
            if (!confirm)
            {
                return "用户在弹窗中取消了删除操作";
            }
            try
            {
                Undo.DestroyObjectImmediate(obj);
                return "成功删除游戏对象：" + name;
            }
            catch (System.Exception e)
            {
                return "删除游戏对象失败：" + e.Message;
            }
        }
    }
}

