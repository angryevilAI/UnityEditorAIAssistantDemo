using UnityEngine;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Linq;
using UnityEditor;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool
    {
        private string GetGameObjectDetailInfo(string args)
        {
            try
            {
                var argsJson = JObject.Parse(args);
                if (!argsJson.ContainsKey("id"))
                {
                    return Utility.Fail("游戏对象名称参数错误");
                }
                var id = int.Parse(argsJson["id"].ToString());
                var obj = Utility.IdToObject(id);
                if (obj == null)
                {
                    return Utility.Fail($"id为{id}的物体不存在");
                }
                if (!(obj is GameObject))
                {
                    return Utility.Fail($"id为{id}的物体存在,但不是GameOBject");
                }
                GameObject gameObject = obj as GameObject;
                var objectInfo = new
                {
                    name = gameObject.name,
                    transform = new
                    {
                        position = gameObject.transform.position.ToString(),
                        rotation = gameObject.transform.rotation.eulerAngles.ToString(),
                        scale = gameObject.transform.localScale.ToString()
                    },
                    layer = gameObject.layer.ToString(),
                    tag = gameObject.tag.ToString(),
                    active = gameObject.activeSelf.ToString(),
                    is_static = gameObject.isStatic.ToString(),
                    components = new List<string>(gameObject.GetComponents<Component>().Select(c => c != null ? c.GetType().Name : "Missing Script")),
                    parent = gameObject.transform.parent != null ? gameObject.transform.parent.name : null
                };
                return Utility.Success(JsonConvert.SerializeObject(objectInfo));
            }
            catch (System.Exception e)
            {
                return Utility.Fail("获取对象信息失败：" + e.Message);
            }
        }
    }
}
