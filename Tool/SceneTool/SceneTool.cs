using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using System.Linq;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

namespace UnityEditorAIAssistant.Tools
{
    public static partial class SceneTool
    {
        [InitializeOnLoadMethod]
        public static void AutoRegister()
        {
            ToolRegister.AddSyncTool("GetAllGameObjectsInfo", "获取所有游戏对象的信息,如非必要不要使用该工具，可以先使用按照名字查询的工具", new ToolArguments(), GetAllGameObjectsInfo);

            ToolRegister.AddSyncTool("GetSelectedGameObjectsInfo", "获取当前用户选中游戏对象的信息", new ToolArguments(), GetSelectedGameObjectsInfo);

            ToolRegister.AddSyncTool("GetGameObjectInfo", "获取指定游戏对象的信息", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name", new ToolProperty(ToolType.String, "游戏对象的名称")}
            },
                required = new string[] { "name" }
            }, GetGameObjectInfo);

            ToolRegister.AddSyncTool("CreateGameObject", "创建一个新的游戏对象，只有Transform组件", new ToolArguments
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
            ToolRegister.AddSyncTool("CreatePrimitive", "创建游戏的基础对象，比如立方体、球体、圆柱、胶囊、平面和四边形", new ToolArguments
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

            ToolRegister.AddSyncTool("AlterGameObject", "修改游戏对象的数据。如果修改父对象的同时修改位置、旋转或缩放，则会先修改父对象再修改位置、旋转或缩放", new ToolArguments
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
            ToolRegister.AddSyncTool("DeleteGameObject", "删除单个游戏对象", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"name",new ToolProperty(ToolType.String,"游戏对象的名称")}
            },
                required = new string[] { "name" }
            }, DeleteGameObject);
            ToolRegister.AddSyncTool("DeleteGameObjects", "删除多个游戏对象", new ToolArguments
            {
                properties = new Dictionary<string, ToolProperty>
            {
                {"names",new ToolProperty(ToolType.Array, "游戏对象的名称列表",new ToolProperty(ToolType.String, "游戏对象名称"))}
            },
                required = new string[] { "names" }
            }, DeleteGameObjects);
            ToolRegister.AddSyncTool("GetSceneViewVisibleGameObjects", "获取当前 Scene 窗口（开发者视角）视野内可见的、包含渲染器的所有游戏对象信息", null, GetSceneViewVisibleGameObjects);
            ToolRegister.AddSyncTool("GetGameViewVisibleGameObjects", "获取当前 Game 窗口（玩家视角）视野内可见的、包含渲染器的所有游戏对象信息", null, GetGameViewVisibleGameObjects);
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

                // 如果在运行时，搜索 DontDestroyOnLoad 场景中的物体
                if (Application.isPlaying)
                {
                    var tempGO = new GameObject("Temp_Find_DontDestroyOnLoad");
                    Object.DontDestroyOnLoad(tempGO);
                    var dontDestroyOnLoadScene = tempGO.scene;
                    var rootObjects = dontDestroyOnLoadScene.GetRootGameObjects();
                    Object.DestroyImmediate(tempGO);

                    foreach (var obj in rootObjects)
                    {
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
            return null;
        }
    }
}
