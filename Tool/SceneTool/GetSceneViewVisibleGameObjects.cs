using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool
    {
        public string GetSceneViewVisibleGameObjects(string args)
        {
            try
            {
                Camera cam = null;
                if (UnityEditor.SceneView.lastActiveSceneView != null)
                {
                    cam = UnityEditor.SceneView.lastActiveSceneView.camera;
                }
                if (cam == null)
                {
                    return Utility.Fail("当前没有活动的 Scene 视图摄像机。请确保打开了 Scene 窗口。");
                }
                Plane[] planes = GeometryUtility.CalculateFrustumPlanes(cam);
#if UNITY_2022_1_OR_NEWER
                var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
#else
                var allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
#endif
                List<object> visibleObjectsList = new List<object>();
                foreach (var obj in allObjects)
                {
                    Renderer renderer = obj.GetComponent<Renderer>();
                    if (renderer != null)
                    {
                        if (GeometryUtility.TestPlanesAABB(planes, renderer.bounds))
                        {
                            visibleObjectsList.Add(new
                            {
                                id = Utility.GetGameObjectId(obj),
                                name = obj.name,
                                layer = obj.layer.ToString(),
                                tag = obj.tag.ToString(),
                                renderer_type = renderer.GetType().Name,
                                transform = new
                                {
                                    position = obj.transform.position.ToString(),
                                    rotation = obj.transform.rotation.eulerAngles.ToString(),
                                    scale = obj.transform.localScale.ToString(),
                                    distance_to_camera = Vector3.Distance(cam.transform.position, obj.transform.position).ToString()
                                }
                            });
                        }
                    }
                }
                if (visibleObjectsList.Count == 0)
                {
                    return Utility.Success("当前摄像机视野内没有包含 Renderer 的游戏对象。");
                }
                return Utility.Success(JsonConvert.SerializeObject(visibleObjectsList));
            }
            catch (System.Exception e)
            {
                return Utility.Fail("获取视野内游戏对象失败：" + e.Message);
            }
        }
    }
}
