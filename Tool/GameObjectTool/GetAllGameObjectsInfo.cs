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
    public partial class GameObjectTool
    {
        private string GetAllGameObjectsInfo(string args)
        {
            List<object> objectList = new List<object>();
            try
            {
                PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
                if (prefabStage != null)
                {
                    var allTransforms = prefabStage.prefabContentsRoot.GetComponentsInChildren<Transform>(true);
                    foreach (var t in allTransforms)
                    {
                        var obj = t.gameObject;
                        objectList.Add(new
                        {
                            name = obj.name,
                            id = Utility.GetGameObjectId(obj),
                            parent = obj.transform.parent != null && obj.transform.parent != prefabStage.prefabContentsRoot.transform
                                     ? obj.transform.parent.name : "null"
                        });
                    }
                }
                else
                {
#if UNITY_2022_1_OR_NEWER
                    var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
                    var allObjects = new List<GameObject>();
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

                    if (Application.isPlaying)
                    {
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
                            id = Utility.GetGameObjectId(obj),
                            parent = obj.transform.parent != null ? obj.transform.parent.name : "null"
                        });
                    }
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
