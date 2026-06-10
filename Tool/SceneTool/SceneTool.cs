using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;
#if UNITY_2021_2_OR_NEWER
using UnityEditor.SceneManagement;
#else
using UnityEditor.Experimental.SceneManagement;
#endif

namespace UnityEditorAIAssistant.Tools
{
    public partial class SceneTool:IToolProvider
    {
        public void RegisterTools(ToolRegister toolRegister)
        {
            toolRegister.AddSyncTool("GetAllGameObjectsInfo", "获取所有游戏对象的信息,如非必要不要使用该工具，可以先使用按照名字查询的工具", new ToolArguments(), GetAllGameObjectsInfo);

            toolRegister.AddSyncTool("GetSelectedGameObjectsInfo", "获取当前用户选中游戏对象的信息", new ToolArguments(), GetSelectedGameObjectsInfo);

            toolRegister.AddSyncTool("GetGameObjectInfo", "获取指定游戏对象的信息", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")}
            },
                required = new string[] { "name" }
            }, GetGameObjectInfo);

            toolRegister.AddSyncTool("CreateGameObject", "创建一个新的游戏对象，只有Transform组件", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象的位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"tag", new ToolProperty(ToolType.String, "游戏对象的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象的层级")},
                {"parent", new ToolProperty(ToolType.String, "游戏对象的父对象名称,不传入则会设置为场景根物体")}
            },
                required = new string[] { "name" }
            }, CreateGameObject);
            toolRegister.AddSyncTool("CreatePrimitive", "创建游戏的基础对象，比如立方体、球体、圆柱、胶囊、平面和四边形", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")},
                {"type", new ToolProperty(ToolType.String, "游戏对象类型",new string[] {"Cube","Sphere","Cylinder","Capsule","Plane","Quad"})},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"tag", new ToolProperty(ToolType.String, "游戏对象的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象的层级")},
                {"parent", new ToolProperty(ToolType.String, "游戏对象要挂载的父对象名称,不传入则会设置为场景根物体")}
            },
                required = new string[] { "name", "type" }
            }, CreatePrimitive);

            toolRegister.AddSyncTool("AlterGameObject", "修改游戏对象的数据。如果修改父对象的同时修改位置、旋转或缩放，则会先修改父对象再修改位置、旋转或缩放", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name",new ToolProperty(ToolType.String,"游戏对象的名称")},
                {"new_name",new ToolProperty(ToolType.String,"游戏对象修改后的名称")},
                {"local_position",new ToolProperty(ToolType.Array, "游戏对象修改后的位置,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象位置坐标分量"))},
                {"local_rotation",new ToolProperty(ToolType.Array, "游戏对象修改后的旋转,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象旋转角度分量"))},
                {"local_scale",new ToolProperty(ToolType.Array, "游戏对象修改后的缩放,格式为 [x, y, z]",new ToolProperty(ToolType.Number, "游戏对象缩放分量"))},
                {"active",new ToolProperty(ToolType.Boolean,"设置游戏对象是否激活")},
                {"tag", new ToolProperty(ToolType.String, "游戏对象修改后的标签")},
                {"layer", new ToolProperty(ToolType.Integer, "游戏对象修改后的层级")},
                {"parent", new ToolProperty(ToolType.String, "游戏对象要挂载的父对象名称,如果要设置为场景根物体请传入字符串\"null\" ")}
            },
                required = new string[] { "name" }
            }, AlterGameObject);
            toolRegister.AddSyncTool("DeleteGameObjects", "删除单个或多个游戏对象", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"names",new ToolProperty(ToolType.Array, "游戏对象的名称列表",new ToolProperty(ToolType.String, "游戏对象名称"))}
            },
                required = new string[] { "names" }
            }, DeleteGameObjects);
            toolRegister.AddSyncTool("GetSceneViewVisibleGameObjects", "获取当前 Scene 窗口（开发者视角）视野内可见的、包含渲染器的所有游戏对象信息", null, GetSceneViewVisibleGameObjects);
            toolRegister.AddSyncTool("GetGameViewVisibleGameObjects", "获取当前 Game 窗口（玩家视角）视野内可见的、包含渲染器的所有游戏对象信息", null, GetGameViewVisibleGameObjects);
        }

        public static GameObject FindGameObject(string name)
        {
            PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null)
            {
                var allTransforms = prefabStage.prefabContentsRoot.GetComponentsInChildren<Transform>(true);
                var match = allTransforms.FirstOrDefault(t => t.name == name);
                return match != null ? match.gameObject : null;
            }
            else
            {
                for(int i=0; i<SceneManager.sceneCount; ++i)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if(!scene.isLoaded) continue;
                    foreach(var obj in scene.GetRootGameObjects())
                    {
                        if(obj.name==name) return obj;
                        var allTransforms=obj.GetComponentsInChildren<Transform>(true);
                        var match=allTransforms.FirstOrDefault(t=>t.name==name);
                        if(match!=null)
                        {
                            return match.gameObject;
                        }
                    } 
                }

                if (Application.isPlaying)
                {
                    GameObject tempGO = null;
                    GameObject[] rootObjects = null;
                    try
                    {
                        tempGO = new GameObject("Temp_Find_DontDestroyOnLoad");
                        Object.DontDestroyOnLoad(tempGO);
                        var dontDestroyOnLoadScene = tempGO.scene;
                        rootObjects = dontDestroyOnLoadScene.GetRootGameObjects();
                    }
                    finally
                    {
                        // 在 try-finally 中保证 tempGO 最终被销毁
                        if (tempGO != null)
                            Object.DestroyImmediate(tempGO);
                    }

                    if (rootObjects != null)
                    {
                        foreach (var obj in rootObjects)
                        {
                            // 跳过已销毁的对象（包括我们创建的 tempGO）
                            if (obj == null) continue;
                            if (obj.name == name) return obj;
                            var allTransforms = obj.GetComponentsInChildren<Transform>(true);
                            var match = allTransforms.FirstOrDefault(t => t.name == name);
                            if (match != null)
                            {
                                return match.gameObject;
                            }
                        }
                    }
                }
            }
            return null;
        }
    }
}
