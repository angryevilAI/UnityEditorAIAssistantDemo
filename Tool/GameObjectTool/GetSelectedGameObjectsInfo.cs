using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public partial class GameObjectTool
    {
        private string GetSelectedGameObjectsInfo(string args)
        {
            var selectedObjects = UnityEditor.Selection.gameObjects;
            List<object> objectList = new List<object>();
            try
            {
                foreach (var obj in selectedObjects)
                {
                    objectList.Add(new
                    {
                        id = Utility.GetGameObjectId(obj),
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
                    });
                }
                return Utility.Success(JsonConvert.SerializeObject(objectList));
            }
            catch (System.Exception e)
            {
                return Utility.Fail("Failed to get object info: " + e.Message);
            }
        }
    }
}
