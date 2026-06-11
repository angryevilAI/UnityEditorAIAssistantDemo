using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.SceneManagement;
#else
using UnityEditor.Experimental.SceneManagement;
using UnityEngine.SceneManagement;
#endif

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool
    {
        private string GetAllGameObjectsInfo(string args)
        {
            List<object> objectList = new List<object>();
            try
            {
                // 检查是否在预制体模式（Prefab Stage）中
                PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
                if (prefabStage != null)
                {
                    // 获取预制体根对象下的所有 Transform（包括未激活的）
                    var allTransforms = prefabStage.prefabContentsRoot.GetComponentsInChildren<Transform>(true);
                    foreach (var t in allTransforms)
                    {
                        var obj = t.gameObject;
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
                            parent = obj.transform.parent != null && obj.transform.parent != prefabStage.prefabContentsRoot.transform
                                     ? obj.transform.parent.name : "null"
                        });
                    }
                }
                else
                {
                    // 正常场景模式
#if UNITY_2022_1_OR_NEWER
                    var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
                    // Unity 2020/2021 兼容：遍历所有场景来获取包括未激活在内的所有对象
                    var allObjects = new List<GameObject>();
                    
                    // 1. 获取常规场景中的物体
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                    {
                        var scene = SceneManager.GetSceneAt(i);
                        if (!scene.isLoaded) continue;
                        var rootObjects = scene.GetRootGameObjects();
                        foreach (var root in rootObjects)
                        {
                            allObjects.Add(root);
                            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                            {
                                if (child != root.transform)
                                    allObjects.Add(child.gameObject);
                            }
                        }
                    }

                    // 2. 获取 DontDestroyOnLoad 场景中的物体 (仅在运行模式下存在)
                    if (Application.isPlaying)
                    {
                        // 黑科技：造一个假物体塞进去，用来拿到场景的引用，然后再干掉它
                        GameObject tempGO = new GameObject("Temp_For_DontDestroyOnLoad");
                        UnityEngine.Object.DontDestroyOnLoad(tempGO);
                        Scene dontDestroyScene = tempGO.scene;
                        UnityEngine.Object.DestroyImmediate(tempGO);

                        if (dontDestroyScene.isLoaded)
                        {
                            var rootObjects = dontDestroyScene.GetRootGameObjects();
                            foreach (var root in rootObjects)
                            {
                                allObjects.Add(root);
                                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                                {
                                    if (child != root.transform)
                                        allObjects.Add(child.gameObject);
                                }
                            }
                        }
                    }
#endif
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
