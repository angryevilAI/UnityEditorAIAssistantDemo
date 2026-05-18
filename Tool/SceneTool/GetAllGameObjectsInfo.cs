using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class SceneTool
    {
        private static string GetAllGameObjectsInfo(string args)
        {
            var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            List<object> objectList = new List<object>();
            try
            {
                foreach (var obj in allObjects)
                {
                    objectList.Add(new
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
                        parent = obj.transform.parent != null ? obj.transform.parent.name : "null"
                    });
                }
                return JsonConvert.SerializeObject(objectList);
            }
            catch (System.Exception e)
            {
                return "获取对象信息失败：" + e.Message;
            }
        }
    }
}
