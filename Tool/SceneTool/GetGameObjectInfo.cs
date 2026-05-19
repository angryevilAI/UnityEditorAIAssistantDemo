using UnityEngine;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Linq;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class SceneTool
    {
        private static string GetGameObjectInfo(string args)
        {
            try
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
                var objectInfo = new
                {
                    name = obj.name,
                    transform = new
                    {
                        position = obj.transform.position.ToString(),
                        rotation = obj.transform.rotation.eulerAngles.ToString(),
                        scale = obj.transform.localScale.ToString()
                    },
                    layer = obj.layer.ToString(),
                    tag = obj.tag.ToString(),
                    active = obj.activeSelf.ToString(),
                    is_static = obj.isStatic.ToString(),
                    components = new List<string>(obj.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "Missing Script")),
                    parent = obj.transform.parent != null ? obj.transform.parent.name : null
                };
                return JsonConvert.SerializeObject(objectInfo);
            }
            catch (System.Exception e)
            {
                return "获取对象信息失败：" + e.Message;
            }
        }
    }
}
