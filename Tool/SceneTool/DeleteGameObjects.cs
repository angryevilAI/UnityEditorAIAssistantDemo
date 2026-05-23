using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class SceneTool
    {
        private static string DeleteGameObjects(string args)
        {
            var argsJson = JObject.Parse(args);
            if (!argsJson.ContainsKey("names"))
            {
                return "游戏对象名称参数错误";
            }
            var names = JArray.Parse(argsJson["names"].ToString());
            string success = "";
            string fail = "";
            bool confirm = EditorUtility.DisplayDialog(
                "AI 操作确认",
                $"AI 助手请求删除游戏对象: '{names}'\n\n你确定要删除它吗？",
                "确定删除",
                "取消"
            );
            if (!confirm)
            {
                return "用户在弹窗中取消了删除操作";
            }
            try
            {
                foreach (var name in names)
                {
                    GameObject obj = GameObject.Find(name.ToString());
                    if (obj == null)
                    {
                        fail += name.ToString() + " ";
                    }
                    else
                    {
                        Undo.DestroyObjectImmediate(obj);
                        success += name.ToString() + " ";
                    }
                }
                return "成功删除游戏对象：" + success + "\n失败游戏对象：" + fail;
            }
            catch (System.Exception e)
            {
                return "删除游戏对象失败：" + e.Message;
            }
        }
    }
}
