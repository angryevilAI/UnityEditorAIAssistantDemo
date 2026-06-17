using UnityEngine;
using Newtonsoft.Json.Linq;
using UnityEditor;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool
    {
        private string DeleteGameObjects(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("ids"))
                {
                    return Utility.Fail("游戏对象名称参数错误");
                }
                var ids = JArray.Parse(argsJson["ids"].ToString());
                StringBuilder success = new StringBuilder();
                StringBuilder fail = new StringBuilder();
                List<GameObject> gameObjectList = new List<GameObject>();
                foreach (var id in ids)
                {
                    Object obj = Utility.IdToObject((int)id);
                    if (obj == null)
                    {
                        fail.AppendLine($"id为{(int)id}的物体不存在");
                        continue;
                    }
                    if (!(obj is GameObject))
                    {
                        fail.AppendLine($"id为{(int)id}的物体不是GameObject");
                        continue;
                    }
                    GameObject gameObject = obj as GameObject;
                    gameObjectList.Add(gameObject);
                }
                string namesString = string.Join(", ", gameObjectList.Select(t => t.name));
                bool confirm = EditorUtility.DisplayDialog(
                    "AI 操作确认",
                    $"AI 助手请求删除游戏对象: '{namesString}'\n\n你确定要删除它吗？",
                    "确定删除",
                    "取消"
                );
                if (!confirm)
                {
                    return Utility.Fail("用户在弹窗中取消了删除操作");
                }
                else
                {
                    foreach (var gameObject in gameObjectList)
                    {
                        success.AppendLine(gameObject.name);
                        Undo.DestroyObjectImmediate(gameObject);
                    }
                    return Utility.Success($"执行删除操作成功。成功：{success}\n失败：{fail}");
                }
            }
            catch (System.Exception e)
            {
                return Utility.Fail($"发生错误：{e.Message}");
            }
        }
    }
}
